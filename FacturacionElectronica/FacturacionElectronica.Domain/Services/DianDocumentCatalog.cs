using FacturacionElectronica.Domain.Enums;

namespace FacturacionElectronica.Domain.Services;

public static class DianDocumentCatalog
{
    public static bool UsesCude(TipoDocumento tipo) => tipo is
        TipoDocumento.NotaCredito or
        TipoDocumento.NotaDebito or
        TipoDocumento.DocumentoEquivalente or
        TipoDocumento.DocumentoEquivalentePos or
        TipoDocumento.NotaAjustePos;

    public static string ResolveInvoiceTypeCode(TipoDocumento tipo, string? overrideCode = null)
    {
        if (overrideCode is { Length: > 0 })
        {
            return overrideCode;
        }

        return tipo switch
        {
            TipoDocumento.FacturaElectronica => "01",
            TipoDocumento.FacturaElectronicaExportacion => "02",
            TipoDocumento.FacturaElectronicaContingencia => "03",
            TipoDocumento.NotaCredito => "91",
            TipoDocumento.NotaDebito => "92",
            TipoDocumento.DocumentoEquivalente => "20",
            TipoDocumento.DocumentoEquivalentePos => "20",
            TipoDocumento.NotaAjustePos => "94",
            _ => "01"
        };
    }

    public static string ResolveCustomizationId(TipoDocumento tipo) => tipo switch
    {
        TipoDocumento.FacturaElectronicaExportacion => "09",
        TipoDocumento.DocumentoEquivalentePos => "10",
        TipoDocumento.NotaAjustePos => "10",
        TipoDocumento.NotaCredito => "20",
        TipoDocumento.NotaDebito => "30",
        _ => "10"
    };

    public static string ResolveProfileId(TipoDocumento tipo) => tipo switch
    {
        TipoDocumento.DocumentoEquivalentePos => "DIAN 2.1: Documento Equivalente POS",
        TipoDocumento.NotaAjustePos => "DIAN 2.1: Nota de Ajuste al Documento Equivalente POS",
        TipoDocumento.NotaCredito => "DIAN 2.1: Nota Crédito de Factura Electrónica de Venta",
        TipoDocumento.NotaDebito => "DIAN 2.1: Nota Débito de Factura Electrónica de Venta",
        _ => "DIAN 2.1: Factura Electrónica de Venta"
    };

    public static string ResolveUuidScheme(TipoDocumento tipo) =>
        UsesCude(tipo) ? "CUDE-SHA384" : "CUFE-SHA384";

    public static string ResolveQrUrl(string uuid, bool ambientePruebas)
    {
        var host = ambientePruebas ? "catalogo-vpfe-hab" : "catalogo-vpfe";
        return $"https://{host}.dian.gov.co/document/searchqr?documentkey={uuid}";
    }

    public static string TipoAmbiente(bool ambientePruebas) => ambientePruebas ? "2" : "1";
}
