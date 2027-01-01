using Facturacion.Shared.Catalog;
using Facturacion.Shared.Dian;
using Facturacion.Shared.Events;
using Facturacion.Shared.Tenant;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Enums;
using FacturacionElectronica.Domain.Interfaces;
using FacturacionElectronica.Domain.ValueObjects;

namespace FacturacionElectronica.Application.Services;

public interface ISaleCompletedDocumentService
{
    Task<DocumentoElectronico> CreateFromSaleAsync(SaleCompleted saleCompleted, CancellationToken cancellationToken = default);
}

public sealed class SaleCompletedDocumentService : ISaleCompletedDocumentService
{
    private readonly IDocumentoElectronicoRepository _documentoRepository;
    private readonly IEmisorRepository _emisorRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly INumeracionDocumentoRepository _numeracionRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;

    public SaleCompletedDocumentService(
        IDocumentoElectronicoRepository documentoRepository,
        IEmisorRepository emisorRepository,
        IClienteRepository clienteRepository,
        INumeracionDocumentoRepository numeracionRepository,
        IUnitOfWork unitOfWork,
        ITenantContext tenantContext)
    {
        _documentoRepository = documentoRepository;
        _emisorRepository = emisorRepository;
        _clienteRepository = clienteRepository;
        _numeracionRepository = numeracionRepository;
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
    }

    public async Task<DocumentoElectronico> CreateFromSaleAsync(
        SaleCompleted saleCompleted,
        CancellationToken cancellationToken = default)
    {
        if (saleCompleted is not { SaleId: var saleId } || saleId == Guid.Empty)
        {
            throw new ArgumentException("El evento SaleCompleted es inválido.", nameof(saleCompleted));
        }

        if (saleCompleted.Items is null or { Count: 0 })
        {
            throw new ArgumentException("El evento SaleCompleted no contiene ítems.", nameof(saleCompleted));
        }

        saleCompleted.ApplyTo(_tenantContext);

        var existing = await _documentoRepository.GetBySaleIdAsync(saleCompleted.SaleId);
        if (existing is { Id: var existingId } && existingId != Guid.Empty)
        {
            return existing;
        }

        if (_tenantContext is not { HasTenant: true })
        {
            throw new InvalidOperationException("El evento no contiene tenant_id.");
        }

        var emisor = await _emisorRepository.GetByNitAsync(_tenantContext.TenantId);
        if (emisor is not { Codigo: { Length: > 0 } })
        {
            throw new InvalidOperationException("No se encontró el emisor del tenant autenticado.");
        }

        var customer = saleCompleted.Customer ?? SaleCustomer.ConsumidorFinal();
        var cliente = await EnsureClienteAsync(customer);

        var tipoDocumento = string.Equals(saleCompleted.RequestedDocumentType, "POS", StringComparison.OrdinalIgnoreCase)
            ? TipoDocumento.DocumentoEquivalentePos
            : TipoDocumento.FacturaElectronica;

        var numeracion = await _numeracionRepository.GetActivaByEmisorAndTipoAsync(emisor.Codigo, tipoDocumento)
            ?? await _numeracionRepository.GetActivaByEmisorAndTipoAsync(emisor.Codigo, TipoDocumento.DocumentoEquivalente);

        if (numeracion is not { Prefijo: { Length: > 0 } })
        {
            throw new InvalidOperationException($"No se encontró numeración activa para {tipoDocumento}.");
        }

        var fechaEmision = saleCompleted.SoldAt == default
            ? DateTime.UtcNow
            : saleCompleted.SoldAt.UtcDateTime;
        var fechaVencimiento = saleCompleted.Payment?.PaymentForm == DianPaymentCatalog.Credito
            ? fechaEmision.AddDays(30)
            : fechaEmision;

        var documento = new DocumentoElectronico(
            numeracion.ObtenerSiguienteNumero(),
            tipoDocumento,
            fechaEmision,
            fechaVencimiento,
            emisor.Codigo,
            cliente.Codigo);

        documento.VincularVenta(
            saleCompleted.SaleId,
            saleCompleted.RequestedDocumentType,
            saleCompleted.Payment?.PaymentForm ?? DianPaymentCatalog.Contado,
            saleCompleted.Payment?.PaymentMeansCode ?? DianPaymentCatalog.Efectivo);
        documento.AsignarDatosPos(emisor.CajaCodigo, emisor.CajeroNombre, emisor.PuntoVentaNombre);

        var orden = 1;
        foreach (var item in saleCompleted.Items)
        {
            var itemDocumento = new ItemDocumento(
                orden++,
                string.IsNullOrWhiteSpace(item.ProductCode) ? item.ProductId.ToString("N")[..12] : item.ProductCode,
                string.IsNullOrWhiteSpace(item.ProductName) ? item.ProductId.ToString() : item.ProductName,
                item.Quantity,
                UnidadMedida.Unidad,
                new ValorMonetario(item.UnitPrice),
                documento.Id);

            if (item.Discount > 0)
            {
                itemDocumento.AplicarDescuento(new ValorMonetario(item.Discount));
            }

            documento.AgregarItem(itemDocumento);

            foreach (var tax in item.Taxes ?? [])
            {
                documento.AgregarImpuesto(CreateTax(documento.Id, itemDocumento.Id, tax, item.Subtotal));
            }
        }

        var bagsAlreadyOnItems = saleCompleted.Items.Any(item =>
            PlasticBagCatalog.IsPlasticBag(item.ProductCode, item.ProductName) ||
            (item.Taxes ?? []).Any(tax => DianTaxCodes.Normalize(tax.Code) == DianTaxCodes.IncBolsas));

        if (saleCompleted.PlasticBagCount > 0 && !bagsAlreadyOnItems)
        {
            var bagItem = new ItemDocumento(
                orden,
                "BOLSA",
                "Bolsa plástica",
                saleCompleted.PlasticBagCount,
                UnidadMedida.Unidad,
                new ValorMonetario(0),
                documento.Id);
            documento.AgregarItem(bagItem);
            documento.AgregarImpuesto(ImpuestoDocumento.CrearConValor(
                TipoImpuesto.INCB,
                0,
                new ValorMonetario(saleCompleted.PlasticBagCount),
                new ValorMonetario(saleCompleted.PlasticBagTaxAmount),
                DianTaxCodes.IncBolsas,
                DianTaxCodes.IncBolsasNombre,
                documento.Id,
                bagItem.Id,
                saleCompleted.PlasticBagRate,
                1m,
                "94"));
        }

        var splits = saleCompleted.Payments is { Count: > 0 }
            ? saleCompleted.Payments
            :
            [
                new SalePaymentSplit(
                    saleCompleted.Payment?.PaymentForm ?? DianPaymentCatalog.Contado,
                    saleCompleted.Payment?.PaymentMeans ?? "efectivo",
                    saleCompleted.Payment?.PaymentMeansCode ?? DianPaymentCatalog.Efectivo,
                    saleCompleted.Payment?.PaymentMeansName ?? "Efectivo",
                    saleCompleted.Totals?.GrandTotal ?? documento.Total.Valor)
            ];

        foreach (var split in splits)
        {
            var pago = new PagoDocumento(
                split.PaymentMeansName,
                new ValorMonetario(split.Amount),
                fechaEmision,
                saleCompleted.SaleId.ToString("N"),
                documento.Id);
            pago.AsignarMedioDian(split.PaymentForm, split.PaymentMeansCode);
            documento.AgregarPago(pago);
        }

        try
        {
            await _documentoRepository.AddAsync(documento);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return documento;
        }
        catch (Exception)
        {
            var duplicated = await _documentoRepository.GetBySaleIdAsync(saleCompleted.SaleId);
            if (duplicated is { Id: var duplicatedId } && duplicatedId != Guid.Empty)
            {
                return duplicated;
            }

            throw;
        }
    }

    private async Task<Cliente> EnsureClienteAsync(SaleCustomer customer)
    {
        var identificacion = string.IsNullOrWhiteSpace(customer.IdentificationNumber)
            ? ConsumidorFinal.IdentificationNumber
            : customer.IdentificationNumber.Trim();

        var existing = await _clienteRepository.GetByIdentificacionAsync(identificacion);
        if (existing is { Codigo: { Length: > 0 } })
        {
            return existing;
        }

        var tipoPersona = string.Equals(customer.IdentificationType, "NIT", StringComparison.OrdinalIgnoreCase)
            ? TipoPersona.PersonaJuridica
            : TipoPersona.PersonaNatural;

        var cliente = new Cliente(
            identificacion,
            string.IsNullOrWhiteSpace(customer.Name) ? ConsumidorFinal.Name : customer.Name,
            tipoPersona,
            TipoResponsabilidadFiscal.NoResponsableIVA,
            new Direccion("No informada", "SN", "Bogotá", "Bogotá D.C.", "Colombia"),
            new InformacionContacto(
                "0000000000",
                string.IsNullOrWhiteSpace(customer.Email) ? ConsumidorFinal.Email : customer.Email));

        await _clienteRepository.AddAsync(cliente);
        await _unitOfWork.SaveChangesAsync();
        return cliente;
    }

    private static ImpuestoDocumento CreateTax(Guid documentoId, Guid itemId, SaleItemTax tax, decimal fallbackBase)
    {
        var code = DianTaxCodes.Normalize(tax.Code);
        var tipo = code switch
        {
            DianTaxCodes.Inc => TipoImpuesto.INC,
            DianTaxCodes.Ibua => TipoImpuesto.IBUA,
            DianTaxCodes.Icui => TipoImpuesto.ICUI,
            DianTaxCodes.IncBolsas => TipoImpuesto.INCB,
            _ => TipoImpuesto.IVA
        };

        var baseAmount = tax.BaseAmount > 0 ? tax.BaseAmount : fallbackBase;
        var isNominal = code is DianTaxCodes.Ibua or DianTaxCodes.IncBolsas;
        return ImpuestoDocumento.CrearConValor(
            tipo,
            isNominal ? 0 : tax.Rate,
            new ValorMonetario(baseAmount),
            new ValorMonetario(tax.Amount),
            code,
            string.IsNullOrWhiteSpace(tax.Name) ? code : tax.Name,
            documentoId,
            itemId,
            tax.PerUnitAmount > 0 ? tax.PerUnitAmount : (isNominal ? tax.Rate : 0m),
            tax.BaseUnitMeasure > 0 ? tax.BaseUnitMeasure : (code == DianTaxCodes.Ibua ? 100m : code == DianTaxCodes.IncBolsas ? 1m : 0m),
            string.IsNullOrWhiteSpace(tax.UnitCode)
                ? (code == DianTaxCodes.Ibua ? "MLT" : code == DianTaxCodes.IncBolsas ? "94" : null)
                : tax.UnitCode);
    }
}
