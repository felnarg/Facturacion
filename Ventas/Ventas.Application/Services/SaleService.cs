using Facturacion.Shared.Catalog;
using Facturacion.Shared.Dian;
using Facturacion.Shared.Events;
using Facturacion.Shared.Sales;
using Facturacion.Shared.Taxes;
using FluentValidation;
using Microsoft.Extensions.Options;
using Ventas.Application.Abstractions;
using Ventas.Application.DTOs;
using Ventas.Application.Options;
using Ventas.Domain.Entities;
using Ventas.Domain.Repositories;
using DomainSaleItem = Ventas.Domain.Entities.SaleItem;

namespace Ventas.Application.Services;

public sealed class SaleService : ISaleService
{
    private readonly ISaleRepository _repository;
    private readonly IEventBus _eventBus;
    private readonly ICatalogProductClient _catalogProductClient;
    private readonly IValidator<CreateSaleRequest> _validator;
    private readonly TaxOptions _taxOptions;

    public SaleService(
        ISaleRepository repository,
        IEventBus eventBus,
        ICatalogProductClient catalogProductClient,
        IValidator<CreateSaleRequest> validator,
        IOptions<TaxOptions> taxOptions)
    {
        _repository = repository;
        _eventBus = eventBus;
        _catalogProductClient = catalogProductClient;
        _validator = validator;
        _taxOptions = taxOptions.Value;
    }

    public async Task<IReadOnlyList<SaleDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var sales = await _repository.GetAllAsync(cancellationToken);
        return sales.Select(Map).ToList();
    }

    public async Task<SaleDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var sale = await _repository.GetByIdAsync(id, cancellationToken);
        return sale is null ? null : Map(sale);
    }

    public async Task<SaleDto> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationException(validation.Errors);
        }

        var saleType = SalePriceTier.Normalize(request.SaleType);
        var calculatedItems = new List<(DomainSaleItem Item, SaleLineCalculation Calculation)>();
        var bagRate = ResolveIncbRate();
        var bagItemsCount = 0;

        foreach (var requestedItem in request.Items)
        {
            var product = await _catalogProductClient.GetByIdAsync(requestedItem.ProductId, cancellationToken);
            if (product is not { Id: var productId } || productId == Guid.Empty)
            {
                throw new InvalidOperationException($"No se encontró el producto {requestedItem.ProductId} en catálogo.");
            }

            var isBag = PlasticBagCatalog.IsPlasticBag(product.Barcode, product.Name, product.InternalProductCode);
            var margin = isBag
                ? 0m
                : ColombianTaxCalculator.ResolveMargin(
                    saleType,
                    product.SalePercentage,
                    product.WholesaleSalePercentage,
                    product.SpecialSalePercentage);
            var unitPrice = ColombianTaxCalculator.CalculateUnitPrice(product.Price, margin);
            var calculation = ColombianTaxCalculator.CalculateLine(
                unitPrice,
                requestedItem.Quantity,
                requestedItem.Discount,
                product.Iva,
                product.ConsumptionTaxPercentage,
                product.IbuaPercentage,
                product.IcuiPercentage,
                product.VolumeMl,
                product.SugarGramsPer100Ml,
                ResolveIbuaLowRate(),
                ResolveIbuaHighRate());

            if (isBag)
            {
                calculation = ColombianTaxCalculator.AttachPlasticBagTax(calculation, bagRate);
                bagItemsCount += requestedItem.Quantity;
            }

            var ibuaTax = calculation.Taxes.FirstOrDefault(tax => tax.Code == DianTaxCodes.Ibua);
            var productCode = string.IsNullOrWhiteSpace(product.Barcode)
                ? product.InternalProductCode.ToString()
                : product.Barcode;
            calculatedItems.Add((
                new DomainSaleItem(
                    product.Id,
                    productCode,
                    product.Name,
                    requestedItem.Quantity,
                    calculation.UnitPrice,
                    calculation.Discount,
                    calculation.Subtotal,
                    product.Iva,
                    AmountOf(calculation, DianTaxCodes.Iva),
                    product.ConsumptionTaxPercentage,
                    AmountOf(calculation, DianTaxCodes.Inc),
                    ibuaTax?.Rate ?? 0m,
                    ibuaTax?.Amount ?? 0m,
                    product.IcuiPercentage,
                    AmountOf(calculation, DianTaxCodes.Icui),
                    calculation.TotalTaxes,
                    calculation.LineTotal,
                    product.VolumeMl,
                    product.SugarGramsPer100Ml),
                calculation));
        }

        var plasticBagCount = bagItemsCount > 0 ? bagItemsCount : request.PlasticBagCount;
        var bagTax = bagItemsCount > 0
            ? ColombianTaxCalculator.CalculatePlasticBagTax(plasticBagCount, bagRate)
            : ColombianTaxCalculator.CalculatePlasticBagTax(request.PlasticBagCount, bagRate);
        var extraBagTax = bagItemsCount > 0 ? 0m : bagTax.Amount;
        var totals = ColombianTaxCalculator.Aggregate(calculatedItems.Select(item => item.Calculation), extraBagTax);

        var paymentMeans = request.PaymentMeans ?? request.PaymentMethod ?? "efectivo";
        var paymentForm = DianPaymentCatalog.ResolvePaymentForm(request.PaymentForm, paymentMeans);
        var paymentMeansCode = DianPaymentCatalog.ResolvePaymentMeansCode(paymentMeans);
        var customer = ResolveCustomer(request);

        var sale = new Sale(
            calculatedItems.Select(item => item.Item),
            customer,
            request.RequestedDocumentType ?? "FEV",
            paymentForm,
            paymentMeans,
            paymentMeansCode,
            saleType,
            plasticBagCount,
            bagRate,
            bagTax.Amount,
            totals.Subtotal,
            totals.TotalDiscount,
            totals.TotalTaxes,
            totals.GrandTotal);

        await _repository.AddAsync(sale, cancellationToken);

        var saleCompleted = BuildEvent(sale);
        await _eventBus.PublishAsync(saleCompleted, "sale.completed", cancellationToken);

        if (paymentForm == DianPaymentCatalog.Credito)
        {
            var creditSaleRequested = new CreditSaleRequested(
                sale.Id,
                sale.CustomerIdentificationType,
                sale.CustomerIdentification,
                sale.GrandTotal,
                DateTime.UtcNow);

            await _eventBus.PublishAsync(creditSaleRequested, "sale.credit.requested", cancellationToken);
        }

        return Map(sale);
    }

    public TaxConfigDto GetTaxConfig()
    {
        return new TaxConfigDto(
            ResolveIncbRate(),
            _taxOptions.UvtValue > 0 ? _taxOptions.UvtValue : ColombianTaxCalculator.DefaultUvtValue,
            ResolveIbuaLowRate(),
            ResolveIbuaHighRate());
    }

    private static SaleCustomerInfo ResolveCustomer(CreateSaleRequest request)
    {
        if (request is not { CustomerIdentification: { Length: > 0 } })
        {
            return SaleCustomerInfo.ConsumidorFinal();
        }

        return new SaleCustomerInfo(
            request.ClienteId,
            string.IsNullOrWhiteSpace(request.CustomerIdentificationType) ? "CC" : request.CustomerIdentificationType,
            request.CustomerIdentification.Trim(),
            string.IsNullOrWhiteSpace(request.CustomerName) ? request.CustomerIdentification.Trim() : request.CustomerName.Trim(),
            string.IsNullOrWhiteSpace(request.CustomerEmail) ? ConsumidorFinal.Email : request.CustomerEmail.Trim());
    }

    private static SaleCompleted BuildEvent(Sale sale)
    {
        return new SaleCompleted(
            sale.Id,
            sale.Items.Select(item => new Facturacion.Shared.Events.SaleItem(item.ProductId, item.Quantity)
            {
                ProductCode = item.ProductCode,
                ProductName = item.ProductName,
                UnitPrice = item.UnitPrice,
                Discount = item.Discount,
                Subtotal = item.Subtotal,
                TotalTaxes = item.TotalTaxes,
                LineTotal = item.LineTotal,
                VolumeMl = item.VolumeMl,
                SugarGramsPer100Ml = item.SugarGramsPer100Ml,
                Taxes = BuildTaxes(item)
            }).ToList())
        {
            SoldAt = sale.SoldAt,
            RequestedDocumentType = sale.RequestedDocumentType,
            Customer = new SaleCustomer(
                sale.ClienteId,
                sale.CustomerIdentificationType,
                sale.CustomerIdentification,
                sale.CustomerName,
                sale.CustomerEmail),
            Payment = new SalePayment(
                sale.PaymentForm,
                sale.PaymentMeans,
                sale.PaymentMeansCode,
                DianPaymentCatalog.ResolvePaymentMeansName(sale.PaymentMeans)),
            Totals = new SaleTotals(sale.Subtotal, sale.TotalDiscount, sale.TotalTaxes, sale.GrandTotal),
            PlasticBagCount = sale.PlasticBagCount,
            PlasticBagTaxAmount = sale.PlasticBagTaxAmount,
            PlasticBagRate = sale.PlasticBagRate
        };
    }

    private static IReadOnlyList<SaleItemTax> BuildTaxes(DomainSaleItem item)
    {
        var taxes = new List<SaleItemTax>
        {
            new(DianTaxCodes.Iva, DianTaxCodes.IvaNombre, item.IvaRate, item.Subtotal, item.IvaAmount)
        };

        if (item.IncAmount > 0 || item.IncRate > 0)
        {
            taxes.Add(new SaleItemTax(DianTaxCodes.Inc, DianTaxCodes.IncNombre, item.IncRate, item.Subtotal, item.IncAmount));
        }

        if (item.IbuaAmount > 0)
        {
            taxes.Add(new SaleItemTax(DianTaxCodes.Ibua, DianTaxCodes.IbuaNombre, item.IbuaRate, item.VolumeMl * item.Quantity, item.IbuaAmount)
            {
                PerUnitAmount = item.IbuaRate,
                BaseUnitMeasure = ColombianTaxCalculator.IbuaBaseUnitMeasureMl,
                UnitCode = "MLT"
            });
        }

        if (item.IcuiAmount > 0 || item.IcuiRate > 0)
        {
            taxes.Add(new SaleItemTax(DianTaxCodes.Icui, DianTaxCodes.IcuiNombre, item.IcuiRate, item.Subtotal, item.IcuiAmount));
        }

        var incbAmount = ColombianTaxCalculator.Round(
            item.TotalTaxes - item.IvaAmount - item.IncAmount - item.IbuaAmount - item.IcuiAmount);
        if (incbAmount > 0 && PlasticBagCatalog.IsPlasticBag(item.ProductCode, item.ProductName))
        {
            var rate = item.Quantity > 0
                ? ColombianTaxCalculator.Round(incbAmount / item.Quantity)
                : ColombianTaxCalculator.DefaultIncbRatePerBag;
            var bagTax = ColombianTaxCalculator.CalculatePlasticBagTax(item.Quantity, rate);
            taxes.Add(new SaleItemTax(DianTaxCodes.IncBolsas, DianTaxCodes.IncBolsasNombre, bagTax.Rate, bagTax.BaseAmount, incbAmount)
            {
                PerUnitAmount = bagTax.PerUnitAmount,
                BaseUnitMeasure = bagTax.BaseUnitMeasure,
                UnitCode = bagTax.UnitCode
            });
        }

        return taxes;
    }

    private static decimal AmountOf(SaleLineCalculation calculation, string code)
    {
        return calculation.Taxes.FirstOrDefault(tax => tax.Code == code)?.Amount ?? 0m;
    }

    private static SaleDto Map(Sale sale)
    {
        return new SaleDto(
            sale.Id,
            sale.CreatedAt,
            sale.SoldAt,
            sale.ClienteId,
            sale.CustomerIdentificationType,
            sale.CustomerIdentification,
            sale.CustomerName,
            sale.CustomerEmail,
            sale.RequestedDocumentType,
            sale.PaymentForm,
            sale.PaymentMeans,
            sale.PaymentMeansCode,
            sale.SaleType,
            sale.PlasticBagCount,
            sale.PlasticBagRate,
            sale.PlasticBagTaxAmount,
            sale.Subtotal,
            sale.TotalDiscount,
            sale.TotalTaxes,
            sale.GrandTotal,
            sale.Items.Select(item => new SaleItemDto(
                item.ProductId,
                item.Quantity,
                item.ProductCode,
                item.ProductName,
                item.UnitPrice,
                item.Discount,
                item.Subtotal,
                item.IvaRate,
                item.IvaAmount,
                item.IncRate,
                item.IncAmount,
                item.IbuaRate,
                item.IbuaAmount,
                item.IcuiRate,
                item.IcuiAmount,
                item.TotalTaxes,
                item.LineTotal,
                BuildTaxes(item).Select(tax => new SaleItemTaxDto(
                    tax.Code,
                    tax.Name,
                    tax.Rate,
                    tax.BaseAmount,
                    tax.Amount,
                    tax.PerUnitAmount,
                    tax.BaseUnitMeasure,
                    tax.UnitCode)).ToList(),
                item.VolumeMl,
                item.SugarGramsPer100Ml
            )).ToList());
    }

    private decimal ResolveIncbRate()
    {
        return _taxOptions.IncbTarifaPorBolsa > 0
            ? _taxOptions.IncbTarifaPorBolsa
            : ColombianTaxCalculator.DefaultIncbRatePerBag;
    }

    private decimal ResolveIbuaLowRate()
    {
        return _taxOptions.IbuaLowRatePer100Ml > 0
            ? _taxOptions.IbuaLowRatePer100Ml
            : ColombianTaxCalculator.DefaultIbuaLowRatePer100Ml;
    }

    private decimal ResolveIbuaHighRate()
    {
        return _taxOptions.IbuaHighRatePer100Ml > 0
            ? _taxOptions.IbuaHighRatePer100Ml
            : ColombianTaxCalculator.DefaultIbuaHighRatePer100Ml;
    }
}
