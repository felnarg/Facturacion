using FacturacionElectronica.Domain.Entities;

namespace FacturacionElectronica.Domain.Interfaces;

public record ResultadoFirma(
    string XmlFirmado,
    string Cufe
);

public interface IFirmaDigitalService
{
    Task<ResultadoFirma> FirmarDocumentoAsync(
        string xmlContent,
        Emisor emisor,
        DocumentoElectronico documento,
        Cliente cliente,
        bool esAmbientePruebas,
        NumeracionDocumento? numeracion = null);
}
