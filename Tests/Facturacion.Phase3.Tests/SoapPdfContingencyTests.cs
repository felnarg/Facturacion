using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Enums;
using FacturacionElectronica.Domain.Exceptions;
using FacturacionElectronica.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;

namespace Facturacion.Phase3.Tests;

[TestFixture]
public sealed class SoapPdfContingencyTests
{
    [Test]
    public void WsSecurityEnvelope_IsSoap12AndTimestampIsSigned()
    {
        using var certificate = TestCertificateFactory.Create();
        var envelope = WsSecuritySoapEnvelopeBuilder.Build(
            "http://wcf.dian.colombia/IWcfDianCustomerServices/SendBillSync",
            DianSoapService.UrlPruebas,
            "<wcf:SendBillSync><wcf:fileName>a.zip</wcf:fileName></wcf:SendBillSync>",
            certificate);

        Assert.Multiple(() =>
        {
            Assert.That(envelope, Does.Contain("http://www.w3.org/2003/05/soap-envelope"));
            Assert.That(envelope, Does.Contain("wsse:BinarySecurityToken"));
            Assert.That(envelope, Does.Contain("wsu:Timestamp"));
            Assert.That(envelope, Does.Contain("wsa:Action"));
            Assert.That(envelope, Does.Contain("SignatureValue"));
            Assert.That(envelope, Does.Not.Contain("SIG_PLACEHOLDER"));
            Assert.That(WsSecuritySoapEnvelopeBuilder.VerifyTimestampSignature(envelope, certificate), Is.True);
        });
    }

    [Test]
    public void DianSoapService_DoesNotSimulateAcceptanceOnNetworkFailure()
    {
        using var certificate = TestCertificateFactory.Create();
        var handler = new FailingHandler();
        var factory = new StubHttpClientFactory(handler);
        var service = new DianSoapService(factory, NullLogger<DianSoapService>.Instance);

        var ex = Assert.ThrowsAsync<DianTransmissionException>(async () =>
            await service.EnviarFacturaSincronaAsync("<Invoice/>", "SETP1", "9001234567", true, certificate));

        Assert.Multiple(() =>
        {
            Assert.That(ex, Is.Not.Null);
            Assert.That(ex!.IsConnectivityFailure, Is.True);
            Assert.That(ex.Message, Does.Not.Contain("SIMULADO"));
        });
    }

    [Test]
    public void PdfAndAttachedDocument_AreGenerated()
    {
        var fixture = DocumentFixture.Create(TipoDocumento.FacturaElectronica, "SETP1");
        fixture.Documento.MarcarComoGenerado("<Invoice/>");
        fixture.Documento.MarcarComoFirmado("<Invoice><ds:SignatureValue>abc</ds:SignatureValue></Invoice>", new string('b', 96));
        fixture.Documento.GenerarQrCode("https://catalogo-vpfe-hab.dian.gov.co/document/searchqr?documentkey=" + new string('b', 96));
        fixture.Documento.RegistrarResultadoDian("ok", true, DateTime.UtcNow, "track", "zip", "00", "<ApplicationResponse/>");

        var pdf = new PdfGeneratorService().GenerarPdf(fixture.Documento, fixture.Emisor, fixture.Cliente, fixture.Numeracion);
        var attached = new AttachedDocumentService().GenerarAttachedDocument(fixture.Documento, fixture.Emisor, fixture.Cliente, true);

        Assert.Multiple(() =>
        {
            Assert.That(pdf, Is.Not.Empty);
            Assert.That(Encoding.ASCII.GetString(pdf[..4]), Is.EqualTo("%PDF"));
            Assert.That(attached, Does.Contain("<AttachedDocument"));
            Assert.That(attached, Does.Contain("ApplicationResponse"));
            Assert.That(attached, Does.Contain("SignatureValue"));
        });
    }

    [Test]
    public void Contingency_TracksFortyEightHourWindow()
    {
        var fixture = DocumentFixture.Create(TipoDocumento.FacturaElectronica, "SETP9");
        fixture.Documento.MarcarPendienteContingencia("04", DateTime.UtcNow.AddHours(48));

        Assert.Multiple(() =>
        {
            Assert.That(fixture.Documento.Estado, Is.EqualTo(EstadoDocumento.PendienteContingencia));
            Assert.That(fixture.Documento.InvoiceTypeCode, Is.EqualTo("04"));
            Assert.That(fixture.Documento.EstaEnVentanaContingencia(DateTime.UtcNow.AddHours(1)), Is.True);
            Assert.That(fixture.Documento.EstaEnVentanaContingencia(DateTime.UtcNow.AddHours(49)), Is.False);
        });

        fixture.Documento.MarcarContingenciaVencida();
        Assert.That(fixture.Documento.Estado, Is.EqualTo(EstadoDocumento.ContingenciaVencida));
    }

    [Test]
    public void Numbering_UsesPrefixPlusConsecutiveWithoutPadding()
    {
        var numeracion = new NumeracionDocumento("SETP", 1, 10, DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddYears(1),
            TipoDocumento.FacturaElectronica, "RES", "9001234567", "CLAVE");
        var first = numeracion.ObtenerSiguienteNumero();
        var second = numeracion.ObtenerSiguienteNumero();

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo("SETP1"));
            Assert.That(second, Is.EqualTo("SETP2"));
            Assert.That(first, Does.Not.Contain("000000"));
        });
    }
}

internal sealed class FailingHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        throw new HttpRequestException("The SSL connection could not be established");
}

internal sealed class StubHttpClientFactory : IHttpClientFactory
{
    private readonly HttpMessageHandler _handler;
    public StubHttpClientFactory(HttpMessageHandler handler) => _handler = handler;
    public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
}
