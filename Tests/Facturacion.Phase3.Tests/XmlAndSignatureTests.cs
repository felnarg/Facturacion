using System.Security.Cryptography.X509Certificates;
using System.Xml.Linq;
using Facturacion.Shared.Crypto;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Enums;
using FacturacionElectronica.Domain.Exceptions;
using FacturacionElectronica.Domain.Interfaces;
using FacturacionElectronica.Domain.ValueObjects;
using FacturacionElectronica.Infrastructure.Services;
using NUnit.Framework;

namespace Facturacion.Phase3.Tests;

[TestFixture]
public sealed class XmlAndSignatureTests
{
    [Test]
    public async Task GenerateInvoiceXml_ContainsDianExtensionsTaxesAndPaymentMeans()
    {
        var fixture = DocumentFixture.Create(TipoDocumento.FacturaElectronica, "SETP1");
        var xml = await new XmlGeneratorService().GenerarXmlUbl21Async(new XmlGenerationRequest
        {
            Documento = fixture.Documento,
            Emisor = fixture.Emisor,
            Cliente = fixture.Cliente,
            Numeracion = fixture.Numeracion,
            AmbientePruebas = true
        });

        var doc = XDocument.Parse(xml);
        Assert.Multiple(() =>
        {
            Assert.That(xml, Does.Contain("<Invoice"));
            Assert.That(xml, Does.Contain("<cbc:InvoiceTypeCode>01</cbc:InvoiceTypeCode>"));
            Assert.That(xml, Does.Contain("sts:DianExtensions"));
            Assert.That(xml, Does.Contain("sts:InvoiceAuthorization"));
            Assert.That(xml, Does.Contain("<cbc:ID>01</cbc:ID>"));
            Assert.That(xml, Does.Contain("<cbc:ID>04</cbc:ID>"));
            Assert.That(xml, Does.Contain("<cbc:ID>22</cbc:ID>"));
            Assert.That(xml, Does.Contain("<cbc:ID>34</cbc:ID>"));
            Assert.That(xml, Does.Contain("<cbc:ID>35</cbc:ID>"));
            Assert.That(xml, Does.Contain("unitCode=\"MLT\""));
            Assert.That(xml, Does.Contain("unitCode=\"94\""));
            Assert.That(xml, Does.Contain("cbc:PerUnitAmount"));
            Assert.That(xml, Does.Contain("cac:PaymentMeans"));
            Assert.That(xml, Does.Contain("cac:LegalMonetaryTotal"));
            Assert.That(doc.Descendants().Any(e => e.Name.LocalName == "InvoiceLine"), Is.True);
        });
    }

    [Test]
    public async Task GeneratePosXml_UsesCudeProfileAndPosExtensions()
    {
        var fixture = DocumentFixture.Create(TipoDocumento.DocumentoEquivalentePos, "POS1");
        var xml = await new XmlGeneratorService().GenerarXmlUbl21Async(new XmlGenerationRequest
        {
            Documento = fixture.Documento,
            Emisor = fixture.Emisor,
            Cliente = fixture.Cliente,
            Numeracion = fixture.Numeracion,
            AmbientePruebas = true
        });

        Assert.Multiple(() =>
        {
            Assert.That(xml, Does.Contain("Documento Equivalente POS"));
            Assert.That(xml, Does.Contain("<cbc:InvoiceTypeCode>20</cbc:InvoiceTypeCode>"));
            Assert.That(xml, Does.Contain("CUDE-SHA384"));
            Assert.That(xml, Does.Contain("sts:InformacionCaja"));
            Assert.That(xml, Does.Contain("sts:Cajero"));
            Assert.That(xml, Does.Contain("sts:FabricanteSoftware"));
        });
    }

    [Test]
    public async Task GenerateCreditAndDebitNotes_IncludeBillingReference()
    {
        var original = DocumentFixture.Create(TipoDocumento.FacturaElectronica, "SETP1");
        original.Documento.MarcarComoGenerado("<Invoice/>");
        original.Documento.MarcarComoFirmado("<Invoice><ds:SignatureValue>abc</ds:SignatureValue></Invoice>", "cufe-original");

        var credit = DocumentFixture.Create(TipoDocumento.NotaCredito, "NC1");
        credit.Documento.VincularDocumentoReferencia(original.Documento.Id, original.Documento.NumeroDocumento, "cufe-original", original.Documento.FechaEmision, "2", "Anulación");
        var debit = DocumentFixture.Create(TipoDocumento.NotaDebito, "ND1");
        debit.Documento.VincularDocumentoReferencia(original.Documento.Id, original.Documento.NumeroDocumento, "cufe-original", original.Documento.FechaEmision, "1", "Intereses");

        var generator = new XmlGeneratorService();
        var creditXml = await generator.GenerarXmlUbl21Async(new XmlGenerationRequest
        {
            Documento = credit.Documento,
            Emisor = credit.Emisor,
            Cliente = credit.Cliente,
            Numeracion = credit.Numeracion,
            DocumentoReferencia = original.Documento
        });
        var debitXml = await generator.GenerarXmlUbl21Async(new XmlGenerationRequest
        {
            Documento = debit.Documento,
            Emisor = debit.Emisor,
            Cliente = debit.Cliente,
            Numeracion = debit.Numeracion,
            DocumentoReferencia = original.Documento
        });

        Assert.Multiple(() =>
        {
            Assert.That(creditXml, Does.Contain("<CreditNote"));
            Assert.That(creditXml, Does.Contain("cac:BillingReference"));
            Assert.That(creditXml, Does.Contain("cac:DiscrepancyResponse"));
            Assert.That(creditXml, Does.Contain("cufe-original"));
            Assert.That(debitXml, Does.Contain("<DebitNote"));
            Assert.That(debitXml, Does.Contain("DebitNoteLine"));
        });
    }

    [Test]
    public async Task Sign_ProducesVerifiableXadesEpes_AndFailsWithoutCertificate()
    {
        var fixture = DocumentFixture.Create(TipoDocumento.FacturaElectronica, "SETP1");
        var xml = await new XmlGeneratorService().GenerarXmlUbl21Async(new XmlGenerationRequest
        {
            Documento = fixture.Documento,
            Emisor = fixture.Emisor,
            Cliente = fixture.Cliente,
            Numeracion = fixture.Numeracion
        });

        using var certificate = TestCertificateFactory.Create();
        var signed = XadesEpesSigner.Sign(xml.Replace("UUID_PLACEHOLDER", new string('a', 96)).Replace("QR_PLACEHOLDER", "https://example"), certificate);

        var missingCertEmisor = fixture.Emisor;
        missingCertEmisor.ActualizarCertificado("", "");
        var firma = new FirmaDigitalService(new CertificateMaterializer(new PassthroughProtector()));

        Assert.Multiple(() =>
        {
            Assert.That(signed, Does.Contain("SignatureValue"));
            Assert.That(signed, Does.Contain("QualifyingProperties"));
            Assert.That(signed, Does.Contain("politicadefirmav2.pdf"));
            Assert.That(signed, Does.Contain("supplier"));
            Assert.That(signed, Does.Contain("X509Certificate"));
            Assert.That(XadesEpesSigner.Verify(signed, certificate), Is.True);
            Assert.That(() => firma.FirmarDocumentoAsync(xml, missingCertEmisor, fixture.Documento, fixture.Cliente, true, fixture.Numeracion),
                Throws.TypeOf<CertificateException>());
        });
    }

    [Test]
    public async Task GenerateInvoiceXml_ConsumidorFinalUsesNoAplicaTaxScheme()
    {
        var fixture = DocumentFixture.Create(TipoDocumento.FacturaElectronica, "SETP2");
        var consumidor = new Cliente(
            "222222222222",
            "CONSUMIDOR FINAL",
            TipoPersona.PersonaNatural,
            TipoResponsabilidadFiscal.NoResponsableIVA,
            new Direccion("No informada", "SN", "Bogotá", "Bogotá D.C.", "Colombia"),
            new InformacionContacto("0000000000", "consumidorfinal@example.com"));

        var xml = await new XmlGeneratorService().GenerarXmlUbl21Async(new XmlGenerationRequest
        {
            Documento = fixture.Documento,
            Emisor = fixture.Emisor,
            Cliente = consumidor,
            Numeracion = fixture.Numeracion,
            AmbientePruebas = true
        });

        Assert.Multiple(() =>
        {
            Assert.That(xml, Does.Contain("schemeName=\"13\""));
            Assert.That(xml, Does.Contain("<cbc:AdditionalAccountID>2</cbc:AdditionalAccountID>"));
            Assert.That(xml, Does.Contain("listName=\"No aplica\">R-99-PN</cbc:TaxLevelCode>"));
            Assert.That(xml, Does.Contain("<cbc:ID>ZZ</cbc:ID>"));
            Assert.That(xml, Does.Contain("<cbc:Name>No aplica</cbc:Name>"));
        });
    }
}

internal sealed class PassthroughProtector : ISecretProtector
{
    public string Protect(string plaintext) => plaintext;
    public string Unprotect(string protectedValue) => protectedValue;
    public bool IsProtected(string value) => false;
}

internal sealed class DocumentFixture
{
    public required Emisor Emisor { get; init; }
    public required Cliente Cliente { get; init; }
    public required NumeracionDocumento Numeracion { get; init; }
    public required DocumentoElectronico Documento { get; init; }

    public static DocumentFixture Create(TipoDocumento tipo, string numero)
    {
        var emisor = new Emisor(
            "9001234567",
            "EMPRESA DE PRUEBA SAS",
            TipoPersona.PersonaJuridica,
            TipoResponsabilidadFiscal.ResponsableIVA,
            new Direccion("Carrera 10", "25-30", "Bogotá", "Bogotá D.C.", "Colombia"),
            new InformacionContacto("6011234567", "contacto@empresadeprueba.com"),
            "RES-2026-001234",
            DateTime.UtcNow.Date,
            "SW123456789",
            "PIN123456");

        var cliente = new Cliente(
            "8001234567",
            "CLIENTE EMPRESARIAL SAS",
            TipoPersona.PersonaJuridica,
            TipoResponsabilidadFiscal.ResponsableIVA,
            new Direccion("Calle 100", "15-20", "Bogotá", "Bogotá D.C.", "Colombia"),
            new InformacionContacto("6019876543", "compras@clienteempresarial.com"));

        var numeracion = new NumeracionDocumento(
            tipo == TipoDocumento.DocumentoEquivalentePos ? "POS" : "SETP",
            1, 1000, DateTime.UtcNow.Date, DateTime.UtcNow.Date.AddYears(1),
            tipo, "RES-TEST", emisor.Codigo, "fc8eac422eba16e22ffd8c6f94b3f40a6e38162c");

        var documento = new DocumentoElectronico(numero, tipo, new DateTime(2026, 12, 29, 15, 0, 0), new DateTime(2026, 12, 30), emisor.Codigo, cliente.Codigo);
        var item = new ItemDocumento(1, "LEC", "Leche", 1, UnidadMedida.Unidad, new ValorMonetario(1000), documento.Id);
        documento.AgregarItem(item);
        AddTax(documento, item.Id, TipoImpuesto.IVA, 19, "01", "IVA", 190);
        AddTax(documento, item.Id, TipoImpuesto.INC, 8, "04", "INC", 80);
        documento.AgregarImpuesto(ImpuestoDocumento.CrearConValor(
            TipoImpuesto.INCB, 0, new ValorMonetario(1), new ValorMonetario(73), "22", "INCB", documento.Id, item.Id, 73m, 1m, "94"));
        documento.AgregarImpuesto(ImpuestoDocumento.CrearConValor(
            TipoImpuesto.IBUA, 0, new ValorMonetario(350), new ValorMonetario(255.50m), "34", "IBUA", documento.Id, item.Id, 73m, 100m, "MLT"));
        AddTax(documento, item.Id, TipoImpuesto.ICUI, 15, "35", "ICUI", 150);
        var pago = new PagoDocumento("Efectivo", new ValorMonetario(documento.Total.Valor), documento.FechaEmision, "REF1", documento.Id);
        pago.AsignarMedioDian("1", "10");
        documento.AgregarPago(pago);

        return new DocumentFixture
        {
            Emisor = emisor,
            Cliente = cliente,
            Numeracion = numeracion,
            Documento = documento
        };
    }

    private static void AddTax(DocumentoElectronico documento, Guid itemId, TipoImpuesto tipo, decimal pct, string code, string name, decimal valor)
    {
        documento.AgregarImpuesto(ImpuestoDocumento.CrearConValor(
            tipo, pct, new ValorMonetario(1000), new ValorMonetario(valor), code, name, documento.Id, itemId));
    }
}
