using System.Globalization;
using System.Text;
using Facturacion.Shared.Dian;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Enums;
using FacturacionElectronica.Domain.Interfaces;
using FacturacionElectronica.Domain.Services;

namespace FacturacionElectronica.Infrastructure.Services;

public sealed class XmlGeneratorService : IXmlGeneratorService
{
    private const string NsCac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private const string NsCbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private const string NsExt = "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2";
    private const string NsSts = "dian.gov:co:facturaelectronica:Structures-2-1";
    private const string NsDs = "http://www.w3.org/2000/09/xmldsig#";
    private const string NsXades = "http://uri.etsi.org/01903/v1.3.2#";
    private const string NsXades141 = "http://uri.etsi.org/01903/v1.4.1#";

    public Task<string> GenerarXmlUbl21Async(
        DocumentoElectronico documento,
        Emisor emisor,
        Cliente cliente,
        NumeracionDocumento numeracion)
    {
        return GenerarXmlUbl21Async(new XmlGenerationRequest
        {
            Documento = documento,
            Emisor = emisor,
            Cliente = cliente,
            Numeracion = numeracion,
            AmbientePruebas = true
        });
    }

    public Task<string> GenerarXmlUbl21Async(XmlGenerationRequest request)
    {
        if (request is not { Documento: not null, Emisor: not null, Cliente: not null, Numeracion: not null })
        {
            throw new ArgumentException("La solicitud de generación XML es inválida.");
        }

        var documento = request.Documento;
        var root = ResolveRoot(documento.TipoDocumento);
        var nsRoot = ResolveRootNamespace(documento.TipoDocumento);
        var xml = new StringBuilder();
        xml.AppendLine("""<?xml version="1.0" encoding="UTF-8" standalone="no"?>""");
        xml.AppendLine($"""<{root} xmlns="{nsRoot}" """);
        xml.AppendLine($"""         xmlns:cac="{NsCac}" """);
        xml.AppendLine($"""         xmlns:cbc="{NsCbc}" """);
        xml.AppendLine($"""         xmlns:ext="{NsExt}" """);
        xml.AppendLine($"""         xmlns:sts="{NsSts}" """);
        xml.AppendLine($"""         xmlns:ds="{NsDs}" """);
        xml.AppendLine($"""         xmlns:xades="{NsXades}" """);
        xml.AppendLine($"""         xmlns:xades141="{NsXades141}">""");

        xml.AppendLine(GenerarUblExtensions(request));

        var fechaEmision = DianHashCalculator.FormatIssueDate(documento.FechaEmision);
        var horaEmision = DianHashCalculator.FormatIssueTime(documento.FechaEmision);
        var ambiente = DianDocumentCatalog.TipoAmbiente(request.AmbientePruebas);
        var scheme = DianDocumentCatalog.ResolveUuidScheme(documento.TipoDocumento);
        var typeCode = string.IsNullOrWhiteSpace(documento.InvoiceTypeCode)
            ? DianDocumentCatalog.ResolveInvoiceTypeCode(documento.TipoDocumento)
            : documento.InvoiceTypeCode;

        xml.AppendLine("  <cbc:UBLVersionID>UBL 2.1</cbc:UBLVersionID>");
        xml.AppendLine($"  <cbc:CustomizationID>{DianDocumentCatalog.ResolveCustomizationId(documento.TipoDocumento)}</cbc:CustomizationID>");
        xml.AppendLine($"  <cbc:ProfileID>{EscapeXml(DianDocumentCatalog.ResolveProfileId(documento.TipoDocumento))}</cbc:ProfileID>");
        xml.AppendLine($"  <cbc:ProfileExecutionID>{ambiente}</cbc:ProfileExecutionID>");
        xml.AppendLine($"  <cbc:ID>{EscapeXml(documento.NumeroDocumento)}</cbc:ID>");
        xml.AppendLine($"""  <cbc:UUID schemeID="{ambiente}" schemeName="{scheme}">UUID_PLACEHOLDER</cbc:UUID>""");
        xml.AppendLine($"  <cbc:IssueDate>{fechaEmision}</cbc:IssueDate>");
        xml.AppendLine($"  <cbc:IssueTime>{horaEmision}</cbc:IssueTime>");

        if (documento.TipoDocumento is TipoDocumento.NotaCredito or TipoDocumento.NotaAjustePos)
        {
            xml.AppendLine($"  <cbc:CreditNoteTypeCode>{typeCode}</cbc:CreditNoteTypeCode>");
        }
        else if (documento.TipoDocumento == TipoDocumento.NotaDebito)
        {
            // DebitNote no usa DebitNoteTypeCode en el anexo FEV; el tipo va en CustomizationID.
        }
        else
        {
            xml.AppendLine($"  <cbc:InvoiceTypeCode>{typeCode}</cbc:InvoiceTypeCode>");
        }

        xml.AppendLine("  <cbc:Note></cbc:Note>");
        xml.AppendLine("  <cbc:DocumentCurrencyCode>COP</cbc:DocumentCurrencyCode>");
        xml.AppendLine($"  <cbc:LineCountNumeric>{documento.Items.Count}</cbc:LineCountNumeric>");

        if (request.DocumentoReferencia is { NumeroDocumento: { Length: > 0 } } referencia)
        {
            xml.AppendLine(GenerarBillingReference(documento, referencia));
        }

        xml.AppendLine(GenerarEmisor(request.Emisor));
        xml.AppendLine(GenerarCliente(request.Cliente));
        xml.AppendLine(GenerarPaymentMeans(documento));

        foreach (var grupo in AgruparImpuestosDocumento(documento))
        {
            xml.AppendLine(GenerarTaxTotal(grupo));
        }

        xml.AppendLine(GenerarTotales(documento));

        foreach (var item in documento.Items.OrderBy(i => i.Orden))
        {
            xml.AppendLine(GenerarLinea(documento, item));
        }

        xml.AppendLine($"</{root}>");
        return Task.FromResult(xml.ToString());
    }

    private static string GenerarUblExtensions(XmlGenerationRequest request)
    {
        var emisor = request.Emisor;
        var numeracion = request.Numeracion;
        var documento = request.Documento;
        var sb = new StringBuilder();
        sb.AppendLine("  <ext:UBLExtensions>");
        sb.AppendLine("    <ext:UBLExtension>");
        sb.AppendLine("      <ext:ExtensionContent>");
        sb.AppendLine("        <sts:DianExtensions>");
        sb.AppendLine("          <sts:InvoiceControl>");
        sb.AppendLine($"            <sts:InvoiceAuthorization>{EscapeXml(numeracion.ResolucionAutorizacion)}</sts:InvoiceAuthorization>");
        sb.AppendLine("            <sts:AuthorizationPeriod>");
        sb.AppendLine($"              <cbc:StartDate>{numeracion.FechaAutorizacion:yyyy-MM-dd}</cbc:StartDate>");
        sb.AppendLine($"              <cbc:EndDate>{numeracion.FechaVencimiento:yyyy-MM-dd}</cbc:EndDate>");
        sb.AppendLine("            </sts:AuthorizationPeriod>");
        sb.AppendLine("            <sts:AuthorizedInvoices>");
        sb.AppendLine($"              <sts:Prefix>{EscapeXml(numeracion.Prefijo)}</sts:Prefix>");
        sb.AppendLine($"              <sts:From>{numeracion.NumeroInicial}</sts:From>");
        sb.AppendLine($"              <sts:To>{numeracion.NumeroFinal}</sts:To>");
        sb.AppendLine("            </sts:AuthorizedInvoices>");
        sb.AppendLine("          </sts:InvoiceControl>");
        sb.AppendLine("          <sts:InvoiceSource>");
        sb.AppendLine("""            <cbc:IdentificationCode listAgencyID="6" listAgencyName="United Nations Economic Commission for Europe" listSchemeURI="urn:oasis:names:specification:ubl:codelist:gc:CountryIdentificationCode-2.1">CO</cbc:IdentificationCode>""");
        sb.AppendLine("          </sts:InvoiceSource>");
        sb.AppendLine("          <sts:SoftwareProvider>");
        sb.AppendLine($"""            <sts:ProviderID schemeAgencyID="195" schemeAgencyName="CO, DIAN" schemeID="{NitDv(emisor.Codigo)}" schemeName="31">{emisor.Codigo}</sts:ProviderID>""");
        sb.AppendLine($"""            <sts:softwareID schemeAgencyID="195" schemeAgencyName="CO, DIAN">{EscapeXml(emisor.SoftwareId)}</sts:softwareID>""");
        sb.AppendLine("          </sts:SoftwareProvider>");
        var securityCode = DianHashCalculator.ComputeSoftwareSecurityCode(emisor.SoftwareId, emisor.PinSoftware, documento.NumeroDocumento);
        sb.AppendLine($"""          <sts:SoftwareSecurityCode schemeAgencyID="195" schemeAgencyName="CO, DIAN">{securityCode}</sts:SoftwareSecurityCode>""");
        sb.AppendLine("          <sts:AuthorizationProvider>");
        sb.AppendLine("""            <sts:AuthorizationProviderID schemeAgencyID="195" schemeAgencyName="CO, DIAN" schemeID="4" schemeName="31">800197268</sts:AuthorizationProviderID>""");
        sb.AppendLine("          </sts:AuthorizationProvider>");
        sb.AppendLine("          <sts:QRCode>QR_PLACEHOLDER</sts:QRCode>");

        if (documento.TipoDocumento is TipoDocumento.DocumentoEquivalentePos or TipoDocumento.NotaAjustePos)
        {
            sb.AppendLine("          <sts:InformacionCaja>");
            sb.AppendLine($"            <sts:PlacaCaja>{EscapeXml(FirstNonEmpty(documento.CajaCodigo, emisor.CajaCodigo))}</sts:PlacaCaja>");
            sb.AppendLine($"            <sts:UbicacionCaja>{EscapeXml(FirstNonEmpty(documento.PuntoVentaNombre, emisor.PuntoVentaNombre))}</sts:UbicacionCaja>");
            sb.AppendLine($"            <sts:Cajero>{EscapeXml(FirstNonEmpty(documento.CajeroNombre, emisor.CajeroNombre))}</sts:Cajero>");
            sb.AppendLine("            <sts:TipoCaja>POS</sts:TipoCaja>");
            sb.AppendLine($"            <sts:CodigoVenta>{EscapeXml(documento.NumeroDocumento)}</sts:CodigoVenta>");
            sb.AppendLine($"            <sts:SubTotal>{DianHashCalculator.FormatAmount(documento.Items.Sum(i => i.ValorTotal.Valor))}</sts:SubTotal>");
            sb.AppendLine("          </sts:InformacionCaja>");
            sb.AppendLine("          <sts:FabricanteSoftware>");
            sb.AppendLine($"            <sts:NombreApellido>{EscapeXml(emisor.SoftwareFabricanteNombre)}</sts:NombreApellido>");
            sb.AppendLine($"            <sts:NombreSoftware>{EscapeXml(emisor.SoftwareNombre)}</sts:NombreSoftware>");
            sb.AppendLine($"            <sts:RazonSocial>{EscapeXml(emisor.RazonSocial)}</sts:RazonSocial>");
            sb.AppendLine("          </sts:FabricanteSoftware>");
            sb.AppendLine("          <sts:BeneficiosComprador>");
            sb.AppendLine($"            <sts:Codigo>{EscapeXml(request.Cliente.Codigo)}</sts:Codigo>");
            sb.AppendLine($"            <sts:NombresApellidos>{EscapeXml(request.Cliente.RazonSocial)}</sts:NombresApellidos>");
            sb.AppendLine("            <sts:Puntos>0</sts:Puntos>");
            sb.AppendLine("          </sts:BeneficiosComprador>");
            sb.AppendLine("          <sts:PuntoVenta>");
            sb.AppendLine($"            <sts:Codigo>{EscapeXml(documento.TenantId)}</sts:Codigo>");
            sb.AppendLine($"            <sts:Nombre>{EscapeXml(FirstNonEmpty(documento.PuntoVentaNombre, emisor.PuntoVentaNombre))}</sts:Nombre>");
            sb.AppendLine("          </sts:PuntoVenta>");
            sb.AppendLine("        </sts:DianExtensions>");
        }
        else
        {
            sb.AppendLine("        </sts:DianExtensions>");
        }

        sb.AppendLine("      </ext:ExtensionContent>");
        sb.AppendLine("    </ext:UBLExtension>");
        sb.AppendLine("    <ext:UBLExtension>");
        sb.AppendLine("      <ext:ExtensionContent>");
        sb.AppendLine("      </ext:ExtensionContent>");
        sb.AppendLine("    </ext:UBLExtension>");
        sb.AppendLine("  </ext:UBLExtensions>");
        return sb.ToString();
    }

    private static string GenerarBillingReference(DocumentoElectronico documento, DocumentoElectronico referencia)
    {
        var scheme = DianDocumentCatalog.ResolveUuidScheme(referencia.TipoDocumento);
        var fecha = DianHashCalculator.FormatIssueDate(referencia.FechaEmision);
        var codigo = string.IsNullOrWhiteSpace(documento.CodigoDiscrepancia) ? "2" : documento.CodigoDiscrepancia;
        var descripcion = string.IsNullOrWhiteSpace(documento.DescripcionDiscrepancia)
            ? "Anulación del documento electrónico"
            : documento.DescripcionDiscrepancia;

        return $"""
              <cac:DiscrepancyResponse>
                <cbc:ReferenceID>{EscapeXml(referencia.NumeroDocumento)}</cbc:ReferenceID>
                <cbc:ResponseCode>{EscapeXml(codigo)}</cbc:ResponseCode>
                <cbc:Description>{EscapeXml(descripcion)}</cbc:Description>
              </cac:DiscrepancyResponse>
              <cac:BillingReference>
                <cac:InvoiceDocumentReference>
                  <cbc:ID>{EscapeXml(referencia.NumeroDocumento)}</cbc:ID>
                  <cbc:UUID schemeName="{scheme}">{EscapeXml(referencia.Cufe)}</cbc:UUID>
                  <cbc:IssueDate>{fecha}</cbc:IssueDate>
                </cac:InvoiceDocumentReference>
              </cac:BillingReference>
            """;
    }

    private static string GenerarEmisor(Emisor emisor)
    {
        var tipoOrg = emisor.TipoPersona == TipoPersona.PersonaJuridica ? "1" : "2";
        var taxLevel = ObtenerTaxLevelCode(emisor.ResponsabilidadFiscal);
        var sb = new StringBuilder();
        sb.AppendLine("  <cac:AccountingSupplierParty>");
        sb.AppendLine($"    <cbc:AdditionalAccountID>{tipoOrg}</cbc:AdditionalAccountID>");
        sb.AppendLine("    <cac:Party>");
        sb.AppendLine("      <cac:PartyName>");
        sb.AppendLine($"        <cbc:Name>{EscapeXml(FirstNonEmpty(emisor.NombreComercial, emisor.RazonSocial))}</cbc:Name>");
        sb.AppendLine("      </cac:PartyName>");
        sb.AppendLine(GenerarDireccion("PhysicalLocation", emisor.Direccion, "11"));
        sb.AppendLine("      <cac:PartyTaxScheme>");
        sb.AppendLine($"        <cbc:RegistrationName>{EscapeXml(emisor.RazonSocial)}</cbc:RegistrationName>");
        sb.AppendLine($"""        <cbc:CompanyID schemeAgencyID="195" schemeAgencyName="CO, DIAN" schemeID="{NitDv(emisor.Codigo)}" schemeName="31">{emisor.Codigo}</cbc:CompanyID>""");
        sb.AppendLine($"        <cbc:TaxLevelCode listName=\"48\">{taxLevel}</cbc:TaxLevelCode>");
        sb.AppendLine(GenerarRegistrationAddress(emisor.Direccion, "11"));
        sb.AppendLine("        <cac:TaxScheme>");
        sb.AppendLine("          <cbc:ID>01</cbc:ID>");
        sb.AppendLine("          <cbc:Name>IVA</cbc:Name>");
        sb.AppendLine("        </cac:TaxScheme>");
        sb.AppendLine("      </cac:PartyTaxScheme>");
        sb.AppendLine("      <cac:PartyLegalEntity>");
        sb.AppendLine($"        <cbc:RegistrationName>{EscapeXml(emisor.RazonSocial)}</cbc:RegistrationName>");
        sb.AppendLine($"""        <cbc:CompanyID schemeAgencyID="195" schemeAgencyName="CO, DIAN" schemeID="{NitDv(emisor.Codigo)}" schemeName="31">{emisor.Codigo}</cbc:CompanyID>""");
        sb.AppendLine("      </cac:PartyLegalEntity>");
        if (emisor.Contacto is { Email: { Length: > 0 } })
        {
            sb.AppendLine("      <cac:Contact>");
            sb.AppendLine($"        <cbc:ElectronicMail>{EscapeXml(emisor.Contacto.Email)}</cbc:ElectronicMail>");
            sb.AppendLine("      </cac:Contact>");
        }
        sb.AppendLine("    </cac:Party>");
        sb.AppendLine("  </cac:AccountingSupplierParty>");
        return sb.ToString();
    }

    private static string GenerarCliente(Cliente cliente)
    {
        var esConsumidorFinal = cliente.EsConsumidorFinal();
        var tipoOrg = cliente.TipoPersona == TipoPersona.PersonaJuridica ? "1" : "2";
        var taxLevel = ObtenerTaxLevelCode(cliente.ResponsabilidadFiscal);
        var schemeName = cliente.TipoPersona == TipoPersona.PersonaJuridica ? "31" : "13";
        var schemeId = cliente.TipoPersona == TipoPersona.PersonaJuridica ? NitDv(cliente.Codigo) : "0";
        var sb = new StringBuilder();
        sb.AppendLine("  <cac:AccountingCustomerParty>");
        sb.AppendLine($"    <cbc:AdditionalAccountID>{tipoOrg}</cbc:AdditionalAccountID>");
        sb.AppendLine("    <cac:Party>");
        sb.AppendLine("      <cac:PartyTaxScheme>");
        sb.AppendLine($"        <cbc:RegistrationName>{EscapeXml(esConsumidorFinal ? "Consumidor Final" : cliente.RazonSocial)}</cbc:RegistrationName>");
        sb.AppendLine($"""        <cbc:CompanyID schemeAgencyID="195" schemeAgencyName="CO, DIAN" schemeID="{schemeId}" schemeName="{schemeName}">{cliente.Codigo}</cbc:CompanyID>""");
        if (esConsumidorFinal)
        {
            sb.AppendLine("        <cbc:TaxLevelCode listName=\"No aplica\">R-99-PN</cbc:TaxLevelCode>");
        }
        else
        {
            sb.AppendLine($"        <cbc:TaxLevelCode listName=\"48\">{taxLevel}</cbc:TaxLevelCode>");
        }
        sb.AppendLine(GenerarRegistrationAddress(cliente.Direccion, cliente.CodigoDepartamento));
        sb.AppendLine("        <cac:TaxScheme>");
        if (esConsumidorFinal)
        {
            sb.AppendLine("          <cbc:ID>ZZ</cbc:ID>");
            sb.AppendLine("          <cbc:Name>No aplica</cbc:Name>");
        }
        else
        {
            sb.AppendLine("          <cbc:ID>01</cbc:ID>");
            sb.AppendLine("          <cbc:Name>IVA</cbc:Name>");
        }
        sb.AppendLine("        </cac:TaxScheme>");
        sb.AppendLine("      </cac:PartyTaxScheme>");
        if (!esConsumidorFinal)
        {
            sb.AppendLine("      <cac:PartyLegalEntity>");
            sb.AppendLine($"        <cbc:RegistrationName>{EscapeXml(cliente.RazonSocial)}</cbc:RegistrationName>");
            sb.AppendLine($"""        <cbc:CompanyID schemeAgencyID="195" schemeAgencyName="CO, DIAN" schemeID="{schemeId}" schemeName="{schemeName}">{cliente.Codigo}</cbc:CompanyID>""");
            sb.AppendLine("      </cac:PartyLegalEntity>");
        }
        if (cliente.Contacto is { Email: { Length: > 0 } })
        {
            sb.AppendLine("      <cac:Contact>");
            sb.AppendLine($"        <cbc:ElectronicMail>{EscapeXml(cliente.Contacto.Email)}</cbc:ElectronicMail>");
            sb.AppendLine("      </cac:Contact>");
        }
        sb.AppendLine("    </cac:Party>");
        sb.AppendLine("  </cac:AccountingCustomerParty>");
        return sb.ToString();
    }

    private static string GenerarPaymentMeans(DocumentoElectronico documento)
    {
        var due = DianHashCalculator.FormatIssueDate(documento.FechaVencimiento);
        var pagos = documento.Pagos.Count > 0
            ? documento.Pagos.ToList()
            : [];

        if (pagos.Count == 0)
        {
            var form = documento.PaymentForm ?? "1";
            var means = documento.PaymentMeansCode ?? "10";
            return $"""
                  <cac:PaymentMeans>
                    <cbc:ID>{EscapeXml(form)}</cbc:ID>
                    <cbc:PaymentMeansCode>{EscapeXml(means)}</cbc:PaymentMeansCode>
                    <cbc:PaymentDueDate>{due}</cbc:PaymentDueDate>
                  </cac:PaymentMeans>
                """;
        }

        return string.Join(
            Environment.NewLine,
            pagos.Select(pago => $"""
                  <cac:PaymentMeans>
                    <cbc:ID>{EscapeXml(pago.PaymentForm ?? documento.PaymentForm ?? "1")}</cbc:ID>
                    <cbc:PaymentMeansCode>{EscapeXml(pago.PaymentMeansCode ?? documento.PaymentMeansCode ?? "10")}</cbc:PaymentMeansCode>
                    <cbc:PaymentDueDate>{due}</cbc:PaymentDueDate>
                  </cac:PaymentMeans>
                """));
    }

    private static string GenerarTaxTotal(TaxGroup grupo)
    {
        var sb = new StringBuilder();
        sb.AppendLine("  <cac:TaxTotal>");
        sb.AppendLine($"""    <cbc:TaxAmount currencyID="COP">{DianHashCalculator.FormatAmount(grupo.Valor)}</cbc:TaxAmount>""");
        sb.AppendLine("    <cac:TaxSubtotal>");
        sb.AppendLine($"""      <cbc:TaxableAmount currencyID="COP">{DianHashCalculator.FormatAmount(grupo.Base)}</cbc:TaxableAmount>""");
        sb.AppendLine($"""      <cbc:TaxAmount currencyID="COP">{DianHashCalculator.FormatAmount(grupo.Valor)}</cbc:TaxAmount>""");
        sb.AppendLine("      <cac:TaxCategory>");
        sb.AppendLine(GenerarTarifaCategoria(grupo, "        "));
        sb.AppendLine("        <cac:TaxScheme>");
        sb.AppendLine($"          <cbc:ID>{grupo.Codigo}</cbc:ID>");
        sb.AppendLine($"          <cbc:Name>{EscapeXml(grupo.Nombre)}</cbc:Name>");
        sb.AppendLine("        </cac:TaxScheme>");
        sb.AppendLine("      </cac:TaxCategory>");
        sb.AppendLine("    </cac:TaxSubtotal>");
        sb.AppendLine("  </cac:TaxTotal>");
        return sb.ToString();
    }

    private static string GenerarTotales(DocumentoElectronico documento)
    {
        var lineExtension = documento.Items.Sum(i => i.ValorTotal.Valor);
        var taxExclusive = lineExtension;
        var payable = documento.Total.Valor;
        return $"""
              <cac:LegalMonetaryTotal>
                <cbc:LineExtensionAmount currencyID="COP">{DianHashCalculator.FormatAmount(lineExtension)}</cbc:LineExtensionAmount>
                <cbc:TaxExclusiveAmount currencyID="COP">{DianHashCalculator.FormatAmount(taxExclusive)}</cbc:TaxExclusiveAmount>
                <cbc:TaxInclusiveAmount currencyID="COP">{DianHashCalculator.FormatAmount(payable)}</cbc:TaxInclusiveAmount>
                <cbc:AllowanceTotalAmount currencyID="COP">{DianHashCalculator.FormatAmount(documento.TotalDescuentos.Valor)}</cbc:AllowanceTotalAmount>
                <cbc:PayableAmount currencyID="COP">{DianHashCalculator.FormatAmount(payable)}</cbc:PayableAmount>
              </cac:LegalMonetaryTotal>
            """;
    }

    private static string GenerarLinea(DocumentoElectronico documento, ItemDocumento item)
    {
        var lineTag = documento.TipoDocumento is TipoDocumento.NotaCredito or TipoDocumento.NotaAjustePos
            ? "CreditNoteLine"
            : documento.TipoDocumento == TipoDocumento.NotaDebito ? "DebitNoteLine" : "InvoiceLine";
        var qtyTag = documento.TipoDocumento is TipoDocumento.NotaCredito or TipoDocumento.NotaAjustePos
            ? "CreditedQuantity"
            : documento.TipoDocumento == TipoDocumento.NotaDebito ? "DebitedQuantity" : "InvoicedQuantity";

        var impuestos = documento.Impuestos.Where(i => i.ItemDocumentoId == item.Id).ToList();
        var sb = new StringBuilder();
        sb.AppendLine($"  <cac:{lineTag}>");
        sb.AppendLine($"    <cbc:ID>{item.Orden}</cbc:ID>");
        sb.AppendLine($"""    <cbc:{qtyTag} unitCode="94">{item.Cantidad.ToString("0.00", CultureInfo.InvariantCulture)}</cbc:{qtyTag}>""");
        sb.AppendLine($"""    <cbc:LineExtensionAmount currencyID="COP">{DianHashCalculator.FormatAmount(item.ValorTotal.Valor)}</cbc:LineExtensionAmount>""");

        foreach (var grupo in impuestos.GroupBy(i => DianTaxCodes.Normalize(i.CodigoTributo)))
        {
            var first = grupo.First();
            sb.AppendLine("    <cac:TaxTotal>");
            sb.AppendLine($"""      <cbc:TaxAmount currencyID="COP">{DianHashCalculator.FormatAmount(grupo.Sum(x => x.Valor.Valor))}</cbc:TaxAmount>""");
            sb.AppendLine("      <cac:TaxSubtotal>");
            sb.AppendLine($"""        <cbc:TaxableAmount currencyID="COP">{DianHashCalculator.FormatAmount(grupo.Sum(x => x.BaseGravable.Valor))}</cbc:TaxableAmount>""");
            sb.AppendLine($"""        <cbc:TaxAmount currencyID="COP">{DianHashCalculator.FormatAmount(grupo.Sum(x => x.Valor.Valor))}</cbc:TaxAmount>""");
            sb.AppendLine("        <cac:TaxCategory>");
            sb.AppendLine(GenerarTarifaCategoria(
                new TaxGroup(
                    grupo.Key,
                    first.NombreTributo,
                    first.Porcentaje,
                    grupo.Sum(x => x.BaseGravable.Valor),
                    grupo.Sum(x => x.Valor.Valor),
                    first.PerUnitAmount,
                    first.BaseUnitMeasure,
                    first.UnitCode,
                    first.EsTarifaNominal()),
                "          "));
            sb.AppendLine("          <cac:TaxScheme>");
            sb.AppendLine($"            <cbc:ID>{grupo.Key}</cbc:ID>");
            sb.AppendLine($"            <cbc:Name>{EscapeXml(first.NombreTributo)}</cbc:Name>");
            sb.AppendLine("          </cac:TaxScheme>");
            sb.AppendLine("        </cac:TaxCategory>");
            sb.AppendLine("      </cac:TaxSubtotal>");
            sb.AppendLine("    </cac:TaxTotal>");
        }

        sb.AppendLine("    <cac:Item>");
        sb.AppendLine($"      <cbc:Description>{EscapeXml(item.Descripcion)}</cbc:Description>");
        sb.AppendLine("      <cac:SellersItemIdentification>");
        sb.AppendLine($"        <cbc:ID>{EscapeXml(item.Codigo)}</cbc:ID>");
        sb.AppendLine("      </cac:SellersItemIdentification>");
        sb.AppendLine("    </cac:Item>");
        sb.AppendLine("    <cac:Price>");
        sb.AppendLine($"""      <cbc:PriceAmount currencyID="COP">{DianHashCalculator.FormatAmount(item.ValorUnitario.Valor)}</cbc:PriceAmount>""");
        sb.AppendLine($"""      <cbc:BaseQuantity unitCode="94">{item.Cantidad.ToString("0.00", CultureInfo.InvariantCulture)}</cbc:BaseQuantity>""");
        sb.AppendLine("    </cac:Price>");
        sb.AppendLine($"  </cac:{lineTag}>");
        return sb.ToString();
    }

    private static IEnumerable<TaxGroup> AgruparImpuestosDocumento(DocumentoElectronico documento)
    {
        return documento.Impuestos
            .GroupBy(i => DianTaxCodes.Normalize(i.CodigoTributo))
            .Select(g => new TaxGroup(
                g.Key,
                g.First().NombreTributo,
                g.First().Porcentaje,
                g.Sum(x => x.BaseGravable.Valor),
                g.Sum(x => x.Valor.Valor),
                g.First().PerUnitAmount,
                g.First().BaseUnitMeasure,
                g.First().UnitCode,
                g.First().EsTarifaNominal()));
    }

    private static string GenerarTarifaCategoria(TaxGroup grupo, string indent)
    {
        if (grupo.EsNominal || grupo.Codigo is DianTaxCodes.Ibua or DianTaxCodes.IncBolsas)
        {
            var unitCode = string.IsNullOrWhiteSpace(grupo.UnitCode)
                ? (grupo.Codigo == DianTaxCodes.Ibua ? "MLT" : "94")
                : grupo.UnitCode;
            var measure = grupo.BaseUnitMeasure > 0
                ? grupo.BaseUnitMeasure
                : (grupo.Codigo == DianTaxCodes.Ibua ? 100m : 1m);
            var perUnit = grupo.PerUnitAmount > 0 ? grupo.PerUnitAmount : grupo.Porcentaje;
            return $"""
{indent}<cbc:BaseUnitMeasure unitCode="{EscapeXml(unitCode)}">{DianHashCalculator.FormatAmount(measure)}</cbc:BaseUnitMeasure>
{indent}<cbc:PerUnitAmount currencyID="COP">{DianHashCalculator.FormatAmount(perUnit)}</cbc:PerUnitAmount>
""";
        }

        return $"{indent}<cbc:Percent>{DianHashCalculator.FormatAmount(grupo.Porcentaje)}</cbc:Percent>";
    }

    private static string GenerarDireccion(string wrapper, Domain.ValueObjects.Direccion direccion, string deptCode)
    {
        return $"""
                  <cac:{wrapper}>
                    <cac:Address>
                      <cbc:ID>{EscapeXml(direccion.CodigoPostal ?? "110111")}</cbc:ID>
                      <cbc:CityName>{EscapeXml(direccion.Ciudad)}</cbc:CityName>
                      <cbc:CountrySubentity>{EscapeXml(direccion.Departamento)}</cbc:CountrySubentity>
                      <cbc:CountrySubentityCode>{EscapeXml(deptCode)}</cbc:CountrySubentityCode>
                      <cac:AddressLine>
                        <cbc:Line>{EscapeXml(direccion.Calle)} {EscapeXml(direccion.Numero)}</cbc:Line>
                      </cac:AddressLine>
                      <cac:Country>
                        <cbc:IdentificationCode>CO</cbc:IdentificationCode>
                      </cac:Country>
                    </cac:Address>
                  </cac:{wrapper}>
            """;
    }

    private static string GenerarRegistrationAddress(Domain.ValueObjects.Direccion direccion, string deptCode)
    {
        return $"""
                    <cac:RegistrationAddress>
                      <cbc:ID>{EscapeXml(direccion.CodigoPostal ?? "110111")}</cbc:ID>
                      <cbc:CityName>{EscapeXml(direccion.Ciudad)}</cbc:CityName>
                      <cbc:CountrySubentity>{EscapeXml(direccion.Departamento)}</cbc:CountrySubentity>
                      <cbc:CountrySubentityCode>{EscapeXml(deptCode)}</cbc:CountrySubentityCode>
                      <cac:AddressLine>
                        <cbc:Line>{EscapeXml(direccion.Calle)} {EscapeXml(direccion.Numero)}</cbc:Line>
                      </cac:AddressLine>
                      <cac:Country>
                        <cbc:IdentificationCode>CO</cbc:IdentificationCode>
                      </cac:Country>
                    </cac:RegistrationAddress>
            """;
    }

    private static string ResolveRoot(TipoDocumento tipo) => tipo switch
    {
        TipoDocumento.NotaCredito or TipoDocumento.NotaAjustePos => "CreditNote",
        TipoDocumento.NotaDebito => "DebitNote",
        _ => "Invoice"
    };

    private static string ResolveRootNamespace(TipoDocumento tipo) => tipo switch
    {
        TipoDocumento.NotaCredito or TipoDocumento.NotaAjustePos => "urn:oasis:names:specification:ubl:schema:xsd:CreditNote-2",
        TipoDocumento.NotaDebito => "urn:oasis:names:specification:ubl:schema:xsd:DebitNote-2",
        _ => "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2"
    };

    private static string ObtenerTaxLevelCode(TipoResponsabilidadFiscal resp) => resp switch
    {
        TipoResponsabilidadFiscal.ResponsableIVA => "O-13",
        TipoResponsabilidadFiscal.NoResponsableIVA => "R-99-PN",
        TipoResponsabilidadFiscal.GranContribuyente => "O-13",
        TipoResponsabilidadFiscal.Autorretenedor => "O-15",
        TipoResponsabilidadFiscal.RegimenSimple => "O-47",
        _ => "R-99-PN"
    };

    private static string NitDv(string nit)
    {
        var digits = new string((nit ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digits.Length == 0)
        {
            return "0";
        }

        int[] pesos = [3, 7, 13, 17, 19, 23, 29, 37, 41, 43, 47, 53, 59, 67, 71];
        var suma = 0;
        var index = 0;
        for (var i = digits.Length - 1; i >= 0 && index < pesos.Length; i--, index++)
        {
            suma += (digits[i] - '0') * pesos[index];
        }

        var residuo = suma % 11;
        return (residuo > 1 ? 11 - residuo : residuo).ToString(CultureInfo.InvariantCulture);
    }

    private static string FirstNonEmpty(string? first, string? second) =>
        first is { Length: > 0 } ? first : second ?? string.Empty;

    private static string EscapeXml(string? s) =>
        string.IsNullOrWhiteSpace(s) ? string.Empty
        : s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    private sealed record TaxGroup(
        string Codigo,
        string Nombre,
        decimal Porcentaje,
        decimal Base,
        decimal Valor,
        decimal PerUnitAmount = 0m,
        decimal BaseUnitMeasure = 0m,
        string? UnitCode = null,
        bool EsNominal = false);
}
