using System.IO.Compression;
using System.Net.Http.Headers;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml.Linq;
using FacturacionElectronica.Domain.Exceptions;
using FacturacionElectronica.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FacturacionElectronica.Infrastructure.Services;

public sealed class DianSoapService : IDianSoapService
{
    public const string UrlPruebas = "https://vpfe-hab.dian.gov.co/WcfDianCustomerServices.svc";
    public const string UrlProduccion = "https://vpfe.dian.gov.co/WcfDianCustomerServices.svc";
    public const string SoapActionPrefix = "http://wcf.dian.colombia/IWcfDianCustomerServices/";

    private readonly HttpClient _httpClient;
    private readonly ILogger<DianSoapService> _logger;

    public DianSoapService(IHttpClientFactory httpClientFactory, ILogger<DianSoapService> logger)
    {
        _httpClient = httpClientFactory.CreateClient("DianSoap");
        _logger = logger;
    }

    public Task<RespuestaDianWs> TransmitirDocumentoAsync(
        string xmlFirmado,
        string numeroDocumento,
        string nitEmisor,
        bool esAmbientePruebas,
        X509Certificate2 certificado)
    {
        var zipBase64 = EmpaquetarEnZip(xmlFirmado, $"{numeroDocumento}.xml");
        var fileName = $"{nitEmisor}{numeroDocumento}.zip";
        var body = $"""
            <wcf:SendBillAsync>
              <wcf:fileName>{fileName}</wcf:fileName>
              <wcf:contentFile>{zipBase64}</wcf:contentFile>
            </wcf:SendBillAsync>
            """;
        var url = esAmbientePruebas ? UrlPruebas : UrlProduccion;
        return EnviarSoapAsync(url, "SendBillAsync", body, certificado);
    }

    public Task<RespuestaDianWs> TransmitirDocumentoPruebasAsync(
        string xmlFirmado,
        string numeroDocumento,
        string testSetId,
        X509Certificate2 certificado)
    {
        var zipBase64 = EmpaquetarEnZip(xmlFirmado, $"{numeroDocumento}.xml");
        var fileName = $"{numeroDocumento}.zip";
        var body = $"""
            <wcf:SendTestSetAsync>
              <wcf:fileName>{fileName}</wcf:fileName>
              <wcf:contentFile>{zipBase64}</wcf:contentFile>
              <wcf:testSetId>{testSetId}</wcf:testSetId>
            </wcf:SendTestSetAsync>
            """;
        return EnviarSoapAsync(UrlPruebas, "SendTestSetAsync", body, certificado);
    }

    public Task<RespuestaDianWs> EnviarFacturaSincronaAsync(
        string xmlFirmado,
        string numeroDocumento,
        string nitEmisor,
        bool esAmbientePruebas,
        X509Certificate2 certificado)
    {
        var zipBase64 = EmpaquetarEnZip(xmlFirmado, $"{numeroDocumento}.xml");
        var fileName = $"{nitEmisor}{numeroDocumento}.zip";
        var body = $"""
            <wcf:SendBillSync>
              <wcf:fileName>{fileName}</wcf:fileName>
              <wcf:contentFile>{zipBase64}</wcf:contentFile>
            </wcf:SendBillSync>
            """;
        var url = esAmbientePruebas ? UrlPruebas : UrlProduccion;
        return EnviarSoapAsync(url, "SendBillSync", body, certificado);
    }

    public Task<RespuestaDianWs> ConsultarEstadoAsync(
        string trackId,
        bool esAmbientePruebas,
        X509Certificate2 certificado)
    {
        var body = $"""
            <wcf:GetStatus>
              <wcf:trackId>{trackId}</wcf:trackId>
            </wcf:GetStatus>
            """;
        var url = esAmbientePruebas ? UrlPruebas : UrlProduccion;
        return EnviarSoapAsync(url, "GetStatus", body, certificado);
    }

    public Task<RespuestaDianWs> ConsultarEstadoZipAsync(
        string zipKey,
        bool esAmbientePruebas,
        X509Certificate2 certificado)
    {
        var body = $"""
            <wcf:GetStatusZip>
              <wcf:trackId>{zipKey}</wcf:trackId>
            </wcf:GetStatusZip>
            """;
        var url = esAmbientePruebas ? UrlPruebas : UrlProduccion;
        return EnviarSoapAsync(url, "GetStatusZip", body, certificado);
    }

    private async Task<RespuestaDianWs> EnviarSoapAsync(
        string url,
        string operacion,
        string bodyInnerXml,
        X509Certificate2 certificado)
    {
        if (certificado is not { HasPrivateKey: true })
        {
            throw new CertificateException("No se puede transmitir a la DIAN sin el certificado del tenant.");
        }

        var action = SoapActionPrefix + operacion;
        var envelope = WsSecuritySoapEnvelopeBuilder.Build(action, url, bodyInnerXml, certificado);

        try
        {
            using var content = new StringContent(envelope, Encoding.UTF8, "application/soap+xml");
            content.Headers.ContentType = new MediaTypeHeaderValue("application/soap+xml")
            {
                CharSet = "utf-8"
            };
            content.Headers.ContentType.Parameters.Add(new NameValueHeaderValue("action", $"\"{action}\""));

            using var response = await _httpClient.PostAsync(url, content);
            var responseXml = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                var fault = ExtraerMensajeSoapFault(responseXml);
                var descripcion = fault ?? $"Error HTTP {(int)response.StatusCode}: {response.ReasonPhrase}";
                _logger.LogError("[DIAN] Error HTTP {Status} en {Operacion}: {Descripcion}", response.StatusCode, operacion, descripcion);
                return new RespuestaDianWs(false, "HTTP_ERROR", descripcion, null, null, DateTime.UtcNow, responseXml, false, false);
            }

            return ParsarRespuestaDian(responseXml, operacion);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "[DIAN] Fallo de red/TLS en {Operacion}", operacion);
            throw new DianTransmissionException($"Fallo de conectividad o TLS al llamar {operacion}: {ex.Message}", ex, true);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "[DIAN] Timeout en {Operacion}", operacion);
            throw new DianTransmissionException($"Timeout al llamar {operacion} a la DIAN.", ex, true);
        }
        catch (DianTransmissionException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[DIAN] Excepción en {Operacion}", operacion);
            throw new DianTransmissionException($"Error transmitiendo a la DIAN ({operacion}): {ex.Message}", ex, false);
        }
    }

    private RespuestaDianWs ParsarRespuestaDian(string responseXml, string operacion)
    {
        try
        {
            var doc = XDocument.Parse(responseXml);
            var faultString = doc.Descendants().FirstOrDefault(e => e.Name.LocalName is "faultstring" or "Text")?.Value;
            if (!string.IsNullOrWhiteSpace(faultString) &&
                doc.Descendants().Any(e => e.Name.LocalName is "Fault" or "faultcode"))
            {
                return new RespuestaDianWs(false, "SOAP_FAULT", faultString, null, null, DateTime.UtcNow, responseXml);
            }

            var statusCode = FindValue(doc, "StatusCode") ?? FindValue(doc, "StatusCode".ToLowerInvariant());
            var description = FindValue(doc, "StatusDescription")
                ?? FindValue(doc, "ErrorMessage")
                ?? FindValue(doc, "StatusMessage")
                ?? string.Empty;
            var trackId = FindValue(doc, "XmlDocumentKey") ?? FindValue(doc, "TrackId") ?? FindValue(doc, "trackId");
            var zipKey = FindValue(doc, "ZipKey") ?? FindValue(doc, "zipKey") ?? trackId;
            var isValidText = FindValue(doc, "IsValid");
            var isValid = string.Equals(isValidText, "true", StringComparison.OrdinalIgnoreCase);
            var xmlBase64 = FindValue(doc, "XmlBase64Bytes");
            string? applicationResponse = null;
            if (xmlBase64 is { Length: > 0 })
            {
                try
                {
                    applicationResponse = Encoding.UTF8.GetString(Convert.FromBase64String(xmlBase64));
                }
                catch (FormatException)
                {
                    applicationResponse = xmlBase64;
                }
            }

            var errorMessages = doc.Descendants()
                .Where(e => e.Name.LocalName is "string" or "ProcessedMessage" or "ErrorMessage")
                .Select(e => e.Value)
                .Where(v => v is { Length: > 0 })
                .Distinct()
                .ToList();
            if (errorMessages.Count > 0 && string.IsNullOrWhiteSpace(description))
            {
                description = string.Join(" | ", errorMessages);
            }

            var codigo = statusCode ?? (isValid ? "00" : zipKey is { Length: > 0 } ? "02" : "PARSE");
            var enProceso = codigo is "02" || (!isValid && zipKey is { Length: > 0 } && codigo is not "00" and not "01");
            var aceptado = isValid || codigo is "00" or "04";

            _logger.LogInformation("[DIAN] {Operacion} Código={Codigo} Aceptado={Aceptado} TrackId={TrackId}",
                operacion, codigo, aceptado, trackId);

            return new RespuestaDianWs(
                aceptado,
                codigo,
                description,
                trackId,
                zipKey,
                DateTime.UtcNow,
                applicationResponse ?? responseXml,
                enProceso && !aceptado);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[DIAN] Error parseando respuesta de {Operacion}", operacion);
            return new RespuestaDianWs(false, "PARSE_ERROR", $"Error al interpretar respuesta DIAN: {ex.Message}", null, null, DateTime.UtcNow, responseXml);
        }
    }

    private static string? FindValue(XDocument doc, string localName) =>
        doc.Descendants().FirstOrDefault(e => e.Name.LocalName == localName)?.Value;

    public static string EmpaquetarEnZip(string xmlFirmado, string nombreArchivo)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = zip.CreateEntry(nombreArchivo, CompressionLevel.Optimal);
            using var es = entry.Open();
            var xmlBytes = Encoding.UTF8.GetBytes(xmlFirmado);
            es.Write(xmlBytes, 0, xmlBytes.Length);
        }

        return Convert.ToBase64String(ms.ToArray());
    }

    private static string? ExtraerMensajeSoapFault(string responseXml)
    {
        if (string.IsNullOrWhiteSpace(responseXml) || !responseXml.TrimStart().StartsWith('<'))
        {
            return null;
        }

        try
        {
            var doc = XDocument.Parse(responseXml);
            var fault11 = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "faultstring");
            if (fault11?.Value is { Length: > 0 })
            {
                return fault11.Value.Trim();
            }

            var reason = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Reason");
            var text = reason?.Elements().FirstOrDefault(e => e.Name.LocalName == "Text")?.Value;
            return text is { Length: > 0 } ? text.Trim() : null;
        }
        catch
        {
            return null;
        }
    }
}
