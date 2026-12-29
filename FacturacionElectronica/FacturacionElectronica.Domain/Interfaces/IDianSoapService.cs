using System.Security.Cryptography.X509Certificates;

namespace FacturacionElectronica.Domain.Interfaces;

public record RespuestaDianWs(
    bool Aceptado,
    string CodigoEstado,
    string Descripcion,
    string? TrackId,
    string? ZipKey,
    DateTime FechaRespuesta,
    string? ApplicationResponseXml = null,
    bool EnProceso = false,
    bool FalloConectividad = false
);

public interface IDianSoapService
{
    Task<RespuestaDianWs> TransmitirDocumentoAsync(
        string xmlFirmado,
        string numeroDocumento,
        string nitEmisor,
        bool esAmbientePruebas,
        X509Certificate2 certificado);

    Task<RespuestaDianWs> TransmitirDocumentoPruebasAsync(
        string xmlFirmado,
        string numeroDocumento,
        string testSetId,
        X509Certificate2 certificado);

    Task<RespuestaDianWs> EnviarFacturaSincronaAsync(
        string xmlFirmado,
        string numeroDocumento,
        string nitEmisor,
        bool esAmbientePruebas,
        X509Certificate2 certificado);

    Task<RespuestaDianWs> ConsultarEstadoAsync(
        string trackId,
        bool esAmbientePruebas,
        X509Certificate2 certificado);

    Task<RespuestaDianWs> ConsultarEstadoZipAsync(
        string zipKey,
        bool esAmbientePruebas,
        X509Certificate2 certificado);
}
