using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Enums;
using FacturacionElectronica.Domain.Exceptions;
using FacturacionElectronica.Domain.Interfaces;
using FacturacionElectronica.Domain.Services;

namespace FacturacionElectronica.Infrastructure.Services;

public sealed class FirmaDigitalService : IFirmaDigitalService
{
    private readonly ICertificateMaterializer _certificateMaterializer;

    public FirmaDigitalService(ICertificateMaterializer certificateMaterializer)
    {
        _certificateMaterializer = certificateMaterializer;
    }

    public Task<ResultadoFirma> FirmarDocumentoAsync(
        string xmlContent,
        Emisor emisor,
        DocumentoElectronico documento,
        Cliente cliente,
        bool esAmbientePruebas,
        NumeracionDocumento? numeracion = null)
    {
        if (xmlContent is not { Length: > 0 })
        {
            throw new InvalidOperationException("No hay XML para firmar.");
        }

        var tipoAmbiente = DianDocumentCatalog.TipoAmbiente(esAmbientePruebas);
        var uuid = ComputeUuid(documento, emisor, cliente, numeracion, tipoAmbiente);
        var qr = DianDocumentCatalog.ResolveQrUrl(uuid, esAmbientePruebas);
        var scheme = DianDocumentCatalog.ResolveUuidScheme(documento.TipoDocumento);

        var xmlConUuid = xmlContent
            .Replace("UUID_PLACEHOLDER", uuid)
            .Replace("CUFE_PLACEHOLDER", uuid)
            .Replace("QR_PLACEHOLDER", qr)
            .Replace("<cbc:ProfileExecutionID>1</cbc:ProfileExecutionID>", $"<cbc:ProfileExecutionID>{tipoAmbiente}</cbc:ProfileExecutionID>")
            .Replace("<cbc:ProfileExecutionID>2</cbc:ProfileExecutionID>", $"<cbc:ProfileExecutionID>{tipoAmbiente}</cbc:ProfileExecutionID>");

        if (!xmlConUuid.Contains($"schemeName=\"{scheme}\"", StringComparison.Ordinal))
        {
            xmlConUuid = xmlConUuid.Replace("schemeName=\"CUFE-SHA384\"", $"schemeName=\"{scheme}\"");
        }

        using var certificate = _certificateMaterializer.Load(emisor);
        var xmlFirmado = XadesEpesSigner.Sign(xmlConUuid, certificate);

        if (xmlFirmado is not { Length: > 0 } || !xmlFirmado.Contains("SignatureValue", StringComparison.Ordinal))
        {
            throw new CertificateException("La firma XAdES-EPES no produjo un XML firmado válido.");
        }

        return Task.FromResult(new ResultadoFirma(xmlFirmado, uuid));
    }

    internal static string ComputeUuid(
        DocumentoElectronico documento,
        Emisor emisor,
        Cliente cliente,
        NumeracionDocumento? numeracion,
        string tipoAmbiente)
    {
        var valFac = documento.Items.Sum(i => i.ValorTotal.Valor);
        var valIva = SumTax(documento, "01");
        var valInc = SumTax(documento, "04");
        var valIca = SumTax(documento, "03");
        var valTot = documento.Total.Valor;
        var numAdq = cliente.EsConsumidorFinal() ? "222222222222" : cliente.Codigo;

        if (DianDocumentCatalog.UsesCude(documento.TipoDocumento))
        {
            return DianHashCalculator.ComputeCude(
                documento.NumeroDocumento,
                documento.FechaEmision,
                valFac,
                valIva,
                valInc,
                valIca,
                valTot,
                emisor.Codigo,
                numAdq,
                emisor.PinSoftware,
                tipoAmbiente);
        }

        var claveTecnica = numeracion?.ClaveTecnica;
        if (claveTecnica is not { Length: > 0 })
        {
            throw new InvalidOperationException("La numeración FEV no tiene ClaveTecnica configurada.");
        }

        return DianHashCalculator.ComputeCufe(
            documento.NumeroDocumento,
            documento.FechaEmision,
            valFac,
            valIva,
            valInc,
            valIca,
            valTot,
            emisor.Codigo,
            numAdq,
            claveTecnica,
            tipoAmbiente);
    }

    private static decimal SumTax(DocumentoElectronico documento, string code) =>
        documento.Impuestos
            .Where(i => string.Equals(i.CodigoTributo, code, StringComparison.OrdinalIgnoreCase) ||
                        (code == "01" && i.TipoImpuesto == TipoImpuesto.IVA) ||
                        (code == "04" && i.TipoImpuesto == TipoImpuesto.INC))
            .Sum(i => i.Valor.Valor);
}
