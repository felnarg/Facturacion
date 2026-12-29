using FacturacionElectronica.Domain.Entities;

namespace FacturacionElectronica.Domain.Interfaces;

public sealed class XmlGenerationRequest
{
    public required DocumentoElectronico Documento { get; init; }
    public required Emisor Emisor { get; init; }
    public required Cliente Cliente { get; init; }
    public required NumeracionDocumento Numeracion { get; init; }
    public bool AmbientePruebas { get; init; } = true;
    public DocumentoElectronico? DocumentoReferencia { get; init; }
}

public interface IXmlGeneratorService
{
    Task<string> GenerarXmlUbl21Async(
        DocumentoElectronico documento,
        Emisor emisor,
        Cliente cliente,
        NumeracionDocumento numeracion);

    Task<string> GenerarXmlUbl21Async(XmlGenerationRequest request);
}
