using Facturacion.Shared.Dian;
using Facturacion.Shared.Events;
using Facturacion.Shared.Taxes;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Ventas.Application.Abstractions;
using Ventas.Application.DTOs;
using Ventas.Application.Options;
using Ventas.Application.Services;
using Ventas.Application.Validation;
using Ventas.Domain.Entities;
using Ventas.Domain.Repositories;

namespace Facturacion.Phase2.Tests;

[TestFixture]
public sealed class SaleServiceTests
{
    [Test]
    public async Task CreateAsync_PersistsServerCalculatedTaxesAndPublishesEnrichedEvent()
    {
        var productId = Guid.NewGuid();
        var repository = new InMemorySaleRepository();
        var eventBus = new CapturingEventBus();
        var service = new SaleService(
            repository,
            eventBus,
            new StubCatalogClient(productId),
            new CreateSaleRequestValidator(),
            Options.Create(new TaxOptions
            {
                IncbTarifaPorBolsa = 73m,
                UvtValue = 55673m,
                IbuaLowRatePer100Ml = 42m,
                IbuaHighRatePer100Ml = 73m
            }));

        var sale = await service.CreateAsync(new CreateSaleRequest(
            [new CreateSaleItemRequest(productId, 2, 100m)],
            "efectivo",
            1m,
            "CC",
            "222222222222",
            RequestedDocumentType: "POS",
            PlasticBagCount: 2));

        var published = eventBus.Events.OfType<SaleCompleted>().Single();
        var expectedUnit = ColombianTaxCalculator.CalculateUnitPrice(1000m, 30m);
        var expectedLine = ColombianTaxCalculator.CalculateLine(expectedUnit, 2, 100m, 19m, 8m, 10m, 15m, 350m, 10m);

        Assert.Multiple(() =>
        {
            Assert.That(sale.Items, Has.Count.EqualTo(1));
            Assert.That(sale.Items[0].UnitPrice, Is.EqualTo(expectedUnit));
            Assert.That(sale.Items[0].IvaAmount, Is.EqualTo(expectedLine.Taxes.Single(t => t.Code == DianTaxCodes.Iva).Amount));
            Assert.That(sale.PlasticBagTaxAmount, Is.EqualTo(146m));
            Assert.That(sale.GrandTotal, Is.EqualTo(expectedLine.LineTotal + 146m));
            Assert.That(published.RequestedDocumentType, Is.EqualTo("POS"));
            Assert.That(published.Customer.IdentificationNumber, Is.EqualTo(ConsumidorFinal.IdentificationNumber));
            Assert.That(published.Items[0].Taxes.Any(t => t.Code == "34"), Is.True);
            Assert.That(published.Items[0].Taxes.Any(t => t.Code == "35"), Is.True);
            Assert.That(published.Items[0].VolumeMl, Is.EqualTo(350m));
            Assert.That(published.Items[0].Taxes.Single(t => t.Code == "34").UnitCode, Is.EqualTo("MLT"));
            Assert.That(published.SoldAt.Offset, Is.EqualTo(TimeSpan.FromHours(-5)));
        });
    }

    [Test]
    public async Task CreateAsync_DefaultsToFevAndConsumidorFinalWhenCustomerIsBlank()
    {
        var productId = Guid.NewGuid();
        var service = new SaleService(
            new InMemorySaleRepository(),
            new CapturingEventBus(),
            new StubCatalogClient(productId),
            new CreateSaleRequestValidator(),
            Options.Create(new TaxOptions()));

        var sale = await service.CreateAsync(new CreateSaleRequest(
            [new CreateSaleItemRequest(productId, 1, 0m)],
            "efectivo",
            1m,
            null,
            null));

        Assert.Multiple(() =>
        {
            Assert.That(sale.RequestedDocumentType, Is.EqualTo("FEV"));
            Assert.That(sale.CustomerIdentification, Is.EqualTo(ConsumidorFinal.IdentificationNumber));
            Assert.That(sale.CustomerName, Is.EqualTo(ConsumidorFinal.Name));
        });
    }

    [Test]
    public void Validator_AllowsFevWithConsumidorFinal_AndRejectsCreditWithoutIdentity()
    {
        var validator = new CreateSaleRequestValidator();
        var productId = Guid.NewGuid();
        var fev = validator.Validate(new CreateSaleRequest(
            [new CreateSaleItemRequest(productId, 1, 0m)],
            "efectivo",
            1m,
            "CC",
            "222222222222",
            RequestedDocumentType: "FEV"));
        var credit = validator.Validate(new CreateSaleRequest(
            [new CreateSaleItemRequest(productId, 1, 0m)],
            "credito",
            1m,
            "CC",
            "222222222222",
            RequestedDocumentType: "FEV",
            PaymentForm: "2"));

        Assert.Multiple(() =>
        {
            Assert.That(fev.IsValid, Is.True);
            Assert.That(credit.IsValid, Is.False);
        });
    }

    [Test]
    public async Task CreateAsync_ChargesIncbOnceWhenBagsAreCatalogProducts()
    {
        var productId = Guid.NewGuid();
        var smallBagId = Guid.NewGuid();
        var service = new SaleService(
            new InMemorySaleRepository(),
            new CapturingEventBus(),
            new StubCatalogClient(productId, smallBagId),
            new CreateSaleRequestValidator(),
            Options.Create(new TaxOptions { IncbTarifaPorBolsa = 73m }));

        var sale = await service.CreateAsync(new CreateSaleRequest(
            [
                new CreateSaleItemRequest(productId, 1, 0m),
                new CreateSaleItemRequest(smallBagId, 2, 0m, IsPackagingBag: true)
            ],
            "efectivo",
            1m,
            "CC",
            "222222222222",
            RequestedDocumentType: "FEV",
            PlasticBagCount: 2));

        var bagLine = sale.Items.Single(item => item.ProductCode == "BOLSA-PEQ");
        Assert.Multiple(() =>
        {
            Assert.That(sale.PlasticBagCount, Is.EqualTo(2));
            Assert.That(sale.PlasticBagTaxAmount, Is.EqualTo(146m));
            Assert.That(bagLine.TotalTaxes, Is.EqualTo(146m + bagLine.IvaAmount));
            Assert.That(bagLine.IsPackagingBag, Is.True);
            Assert.That(sale.GrandTotal, Is.EqualTo(sale.Items.Sum(item => item.LineTotal)));
        });
    }

    [Test]
    public async Task CreateAsync_BagSoldAsMerchandise_DoesNotChargeIncb()
    {
        var productId = Guid.NewGuid();
        var smallBagId = Guid.NewGuid();
        var sale = await CreateBagSaleAsync(productId, smallBagId, bagPrice: 80m, bagIva: 19m, packaging: false, exempt: false);

        var bagLine = sale.Items.Single(item => item.ProductCode == "BOLSA-PEQ");
        Assert.Multiple(() =>
        {
            Assert.That(bagLine.IsPackagingBag, Is.False);
            Assert.That(bagLine.IvaAmount, Is.EqualTo(30.4m));
            Assert.That(bagLine.Taxes.Any(tax => tax.Code == "22"), Is.False);
            Assert.That(sale.PlasticBagTaxAmount, Is.EqualTo(0m));
            Assert.That(bagLine.LineTotal, Is.EqualTo(190.4m));
        });
    }

    [Test]
    public async Task CreateAsync_FreePackagingBag_ChargesOnlyIncb()
    {
        var productId = Guid.NewGuid();
        var smallBagId = Guid.NewGuid();
        var sale = await CreateBagSaleAsync(productId, smallBagId, bagPrice: 0m, bagIva: 19m, packaging: true, exempt: false);

        var bagLine = sale.Items.Single(item => item.ProductCode == "BOLSA-PEQ");
        Assert.Multiple(() =>
        {
            Assert.That(bagLine.IvaAmount, Is.EqualTo(0m));
            Assert.That(bagLine.Taxes.Single(tax => tax.Code == "22").Amount, Is.EqualTo(146m));
            Assert.That(sale.PlasticBagTaxAmount, Is.EqualTo(146m));
            Assert.That(bagLine.LineTotal, Is.EqualTo(146m));
        });
    }

    [Test]
    public async Task CreateAsync_PaidPackagingBag_ChargesIvaAndIncbSeparately()
    {
        var productId = Guid.NewGuid();
        var smallBagId = Guid.NewGuid();
        var sale = await CreateBagSaleAsync(productId, smallBagId, bagPrice: 80m, bagIva: 19m, packaging: true, exempt: false);

        var bagLine = sale.Items.Single(item => item.ProductCode == "BOLSA-PEQ");
        Assert.Multiple(() =>
        {
            Assert.That(bagLine.IvaAmount, Is.EqualTo(30.4m));
            Assert.That(bagLine.Taxes.Single(tax => tax.Code == "22").Amount, Is.EqualTo(146m));
            Assert.That(bagLine.TotalTaxes, Is.EqualTo(176.4m));
            Assert.That(bagLine.LineTotal, Is.EqualTo(336.4m));
        });
    }

    [Test]
    public async Task CreateAsync_ExemptPackagingBag_DoesNotChargeIncb()
    {
        var productId = Guid.NewGuid();
        var smallBagId = Guid.NewGuid();
        var sale = await CreateBagSaleAsync(productId, smallBagId, bagPrice: 80m, bagIva: 19m, packaging: true, exempt: true);

        var bagLine = sale.Items.Single(item => item.ProductCode == "BOLSA-PEQ");
        Assert.Multiple(() =>
        {
            Assert.That(bagLine.Taxes.Any(tax => tax.Code == "22"), Is.False);
            Assert.That(sale.PlasticBagTaxAmount, Is.EqualTo(0m));
            Assert.That(bagLine.IvaAmount, Is.EqualTo(30.4m));
        });
    }

    private static async Task<SaleDto> CreateBagSaleAsync(
        Guid productId,
        Guid smallBagId,
        decimal bagPrice,
        decimal bagIva,
        bool packaging,
        bool exempt)
    {
        var service = new SaleService(
            new InMemorySaleRepository(),
            new CapturingEventBus(),
            new StubCatalogClient(productId, smallBagId, bagPrice, bagIva, exempt),
            new CreateSaleRequestValidator(),
            Options.Create(new TaxOptions { IncbTarifaPorBolsa = 73m, IssuerIsIvaResponsible = true }));

        return await service.CreateAsync(new CreateSaleRequest(
            [
                new CreateSaleItemRequest(productId, 1, 0m),
                new CreateSaleItemRequest(smallBagId, 2, 0m, IsPackagingBag: packaging)
            ],
            "efectivo",
            1m,
            "CC",
            "222222222222",
            RequestedDocumentType: "FEV"));
    }

    [Test]
    public async Task CreateAsync_SplitPayments_PublishesOnlyCreditPortionToKardex()
    {
        var productId = Guid.NewGuid();
        var eventBus = new CapturingEventBus();
        var service = new SaleService(
            new InMemorySaleRepository(),
            eventBus,
            new StubCatalogClient(productId),
            new CreateSaleRequestValidator(),
            Options.Create(new TaxOptions()));

        var sale = await service.CreateAsync(new CreateSaleRequest(
            [new CreateSaleItemRequest(productId, 1, 0m)],
            "efectivo",
            1m,
            "CC",
            "1234567890",
            CustomerName: "Ana",
            Payments:
            [
                new CreateSalePaymentRequest("efectivo", 400m),
                new CreateSalePaymentRequest("credito", 5000m)
            ]));

        var credit = eventBus.Events.OfType<CreditSaleRequested>().Single();
        var completed = eventBus.Events.OfType<SaleCompleted>().Single();
        Assert.Multiple(() =>
        {
            Assert.That(sale.Payments, Has.Count.EqualTo(2));
            Assert.That(sale.PaymentForm, Is.EqualTo(DianPaymentCatalog.Credito));
            Assert.That(credit.Amount, Is.EqualTo(sale.GrandTotal));
            Assert.That(completed.Payments, Has.Count.EqualTo(2));
            Assert.That(completed.Payments.Any(payment => payment.PaymentMeans == "credito"), Is.True);
        });
    }

    [Test]
    public void Validator_RejectsSplitCreditWithoutIdentifiedCustomer()
    {
        var validator = new CreateSaleRequestValidator();
        var result = validator.Validate(new CreateSaleRequest(
            [new CreateSaleItemRequest(Guid.NewGuid(), 1, 0m)],
            "efectivo",
            1m,
            "CC",
            "222222222222",
            Payments:
            [
                new CreateSalePaymentRequest("efectivo", 100m),
                new CreateSalePaymentRequest("credito", 50m)
            ]));

        Assert.That(result.IsValid, Is.False);
    }

    [Test]
    public void GetTaxConfig_Returns2027Defaults()
    {
        var service = new SaleService(
            new InMemorySaleRepository(),
            new CapturingEventBus(),
            new StubCatalogClient(Guid.NewGuid()),
            new CreateSaleRequestValidator(),
            Options.Create(new TaxOptions()));

        var config = service.GetTaxConfig();
        Assert.Multiple(() =>
        {
            Assert.That(config.UvtValue, Is.EqualTo(55673m));
            Assert.That(config.IncbRate, Is.EqualTo(73m));
            Assert.That(config.IbuaLowRatePer100Ml, Is.EqualTo(42m));
            Assert.That(config.IbuaHighRatePer100Ml, Is.EqualTo(73m));
        });
    }

    private sealed class StubCatalogClient : ICatalogProductClient
    {
        private readonly Guid _productId;
        private readonly Guid? _smallBagId;
        private readonly decimal _bagPrice;
        private readonly decimal _bagIva;
        private readonly bool _bagExempt;

        public StubCatalogClient(
            Guid productId,
            Guid? smallBagId = null,
            decimal bagPrice = 80m,
            decimal bagIva = 19m,
            bool bagExempt = false)
        {
            _productId = productId;
            _smallBagId = smallBagId;
            _bagPrice = bagPrice;
            _bagIva = bagIva;
            _bagExempt = bagExempt;
        }

        public Task<CatalogProductSnapshot?> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default)
        {
            if (_smallBagId is { } bagId && productId == bagId)
            {
                return Task.FromResult<CatalogProductSnapshot?>(new CatalogProductSnapshot(
                    bagId, "Bolsa plástica pequeña", 90001, _bagPrice, 0m, 0m, 0m, _bagIva, 0m, 0m, 0m, 0m, 0m, "BOLSA-PEQ", _bagExempt));
            }

            if (productId != _productId)
            {
                return Task.FromResult<CatalogProductSnapshot?>(null);
            }

            return Task.FromResult<CatalogProductSnapshot?>(new CatalogProductSnapshot(
                _productId, "Gaseosa", 50001, 1000m, 30m, 25m, 20m, 19m, 8m, 10m, 15m, 350m, 10m));
        }
    }

    private sealed class InMemorySaleRepository : ISaleRepository
    {
        private readonly List<Sale> _sales = [];

        public Task AddAsync(Sale sale, CancellationToken cancellationToken = default)
        {
            _sales.Add(sale);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Sale>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Sale>>(_sales);

        public Task<IReadOnlyList<Sale>> GetByCustomerAsync(
            Guid? customerId,
            string? identification,
            CancellationToken cancellationToken = default)
        {
            var matches = _sales.Where(sale =>
                (customerId is { } id && id != Guid.Empty && sale.ClienteId == id) ||
                (!string.IsNullOrWhiteSpace(identification) &&
                 sale.CustomerIdentification == identification.Trim()))
                .OrderByDescending(sale => sale.CreatedAt)
                .ToList();
            return Task.FromResult<IReadOnlyList<Sale>>(matches);
        }

        public Task<Sale?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_sales.FirstOrDefault(sale => sale.Id == id));
    }

    private sealed class CapturingEventBus : IEventBus
    {
        public List<object> Events { get; } = [];

        public Task PublishAsync<T>(T @event, string routingKey, CancellationToken cancellationToken = default)
        {
            Events.Add(@event!);
            return Task.CompletedTask;
        }
    }
}
