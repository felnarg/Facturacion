using FacturacionElectronica.Domain.Entities;

namespace FacturacionElectronica.Domain.Interfaces;

public interface IPdfGeneratorService
{
    byte[] GenerarPdf(DocumentoElectronico documento, Emisor emisor, Cliente cliente, NumeracionDocumento? numeracion);
}

public interface IAttachedDocumentService
{
    string GenerarAttachedDocument(
        DocumentoElectronico documento,
        Emisor emisor,
        Cliente cliente,
        bool ambientePruebas);
}

public sealed class ThermalReceiptDto
{
    public string NumeroDocumento { get; init; } = string.Empty;
    public string TipoDocumento { get; init; } = string.Empty;
    public string Estado { get; init; } = string.Empty;
    public DateTime FechaEmision { get; init; }
    public string EmisorNombre { get; init; } = string.Empty;
    public string EmisorNit { get; init; } = string.Empty;
    public string ClienteNombre { get; init; } = string.Empty;
    public string ClienteIdentificacion { get; init; } = string.Empty;
    public string Resolucion { get; init; } = string.Empty;
    public string Prefijo { get; init; } = string.Empty;
    public long RangoDesde { get; init; }
    public long RangoHasta { get; init; }
    public DateTime? ResolucionDesde { get; init; }
    public DateTime? ResolucionHasta { get; init; }
    public string CufeCude { get; init; } = string.Empty;
    public string QrUrl { get; init; } = string.Empty;
    public decimal Subtotal { get; init; }
    public decimal TotalImpuestos { get; init; }
    public decimal Total { get; init; }
    public IReadOnlyList<ThermalReceiptLineDto> Lineas { get; init; } = [];
    public IReadOnlyList<ThermalReceiptPaymentDto> Pagos { get; init; } = [];
}

public sealed class ThermalReceiptPaymentDto
{
    public string MetodoPago { get; init; } = string.Empty;
    public decimal Valor { get; init; }
}

public sealed class ThermalReceiptLineDto
{
    public string Descripcion { get; init; } = string.Empty;
    public decimal Cantidad { get; init; }
    public decimal ValorUnitario { get; init; }
    public decimal ValorTotal { get; init; }
    public IReadOnlyList<ThermalReceiptTaxDto> Impuestos { get; init; } = [];
}

public sealed class ThermalReceiptTaxDto
{
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public decimal Porcentaje { get; init; }
    public decimal Valor { get; init; }
    public decimal PerUnitAmount { get; init; }
    public decimal BaseUnitMeasure { get; init; }
    public string UnitCode { get; init; } = string.Empty;
    public bool EsTarifaNominal { get; init; }
    public string RateLabel { get; init; } = string.Empty;
}
