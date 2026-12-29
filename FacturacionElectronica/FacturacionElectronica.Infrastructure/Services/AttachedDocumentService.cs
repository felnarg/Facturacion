using System.Text;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Interfaces;
using FacturacionElectronica.Domain.Services;

namespace FacturacionElectronica.Infrastructure.Services;

public sealed class AttachedDocumentService : IAttachedDocumentService
{
    public string GenerarAttachedDocument(
        DocumentoElectronico documento,
        Emisor emisor,
        Cliente cliente,
        bool ambientePruebas)
    {
        var ambiente = DianDocumentCatalog.TipoAmbiente(ambientePruebas);
        var fecha = DianHashCalculator.FormatIssueDate(DateTime.UtcNow);
        var hora = DianHashCalculator.FormatIssueTime(DateTime.UtcNow);
        var signed = documento.XmlFirmado ?? string.Empty;
        var applicationResponse = string.IsNullOrWhiteSpace(documento.ApplicationResponseXml)
            ? "<ApplicationResponse/>"
            : documento.ApplicationResponseXml;

        var sb = new StringBuilder();
        sb.AppendLine("""<?xml version="1.0" encoding="UTF-8" standalone="no"?>""");
        sb.AppendLine("""<AttachedDocument xmlns="urn:oasis:names:specification:ubl:schema:xsd:AttachedDocument-2" xmlns:cac="urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2" xmlns:cbc="urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2">""");
        sb.AppendLine("  <cbc:UBLVersionID>UBL 2.1</cbc:UBLVersionID>");
        sb.AppendLine("  <cbc:CustomizationID>Documentos adjuntos</cbc:CustomizationID>");
        sb.AppendLine("  <cbc:ProfileID>Factura Electrónica de Venta</cbc:ProfileID>");
        sb.AppendLine($"  <cbc:ProfileExecutionID>{ambiente}</cbc:ProfileExecutionID>");
        sb.AppendLine($"  <cbc:ID>{Escape(documento.NumeroDocumento)}</cbc:ID>");
        sb.AppendLine($"  <cbc:IssueDate>{fecha}</cbc:IssueDate>");
        sb.AppendLine($"  <cbc:IssueTime>{hora}</cbc:IssueTime>");
        sb.AppendLine("  <cbc:DocumentType>Contenedor de Factura Electrónica</cbc:DocumentType>");
        sb.AppendLine("  <cac:ParentDocumentLineReference>");
        sb.AppendLine("    <cbc:LineID>1</cbc:LineID>");
        sb.AppendLine("    <cac:DocumentReference>");
        sb.AppendLine($"      <cbc:ID>{Escape(documento.NumeroDocumento)}</cbc:ID>");
        sb.AppendLine($"      <cbc:UUID schemeName=\"{DianDocumentCatalog.ResolveUuidScheme(documento.TipoDocumento)}\">{Escape(documento.Cufe)}</cbc:UUID>");
        sb.AppendLine($"      <cbc:IssueDate>{DianHashCalculator.FormatIssueDate(documento.FechaEmision)}</cbc:IssueDate>");
        sb.AppendLine("      <cbc:DocumentType>ApplicationResponse</cbc:DocumentType>");
        sb.AppendLine("      <cac:Attachment>");
        sb.AppendLine("        <cac:ExternalReference>");
        sb.AppendLine("          <cbc:MimeCode>text/xml</cbc:MimeCode>");
        sb.AppendLine("          <cbc:EncodingCode>UTF-8</cbc:EncodingCode>");
        sb.AppendLine($"          <cbc:Description><![CDATA[{applicationResponse}]]></cbc:Description>");
        sb.AppendLine("        </cac:ExternalReference>");
        sb.AppendLine("      </cac:Attachment>");
        sb.AppendLine("    </cac:DocumentReference>");
        sb.AppendLine("  </cac:ParentDocumentLineReference>");
        sb.AppendLine("  <cac:Attachment>");
        sb.AppendLine("    <cac:ExternalReference>");
        sb.AppendLine("      <cbc:MimeCode>text/xml</cbc:MimeCode>");
        sb.AppendLine("      <cbc:EncodingCode>UTF-8</cbc:EncodingCode>");
        sb.AppendLine($"      <cbc:Description><![CDATA[{signed}]]></cbc:Description>");
        sb.AppendLine("    </cac:ExternalReference>");
        sb.AppendLine("  </cac:Attachment>");
        sb.AppendLine("  <cac:SenderParty>");
        sb.AppendLine("    <cac:PartyTaxScheme>");
        sb.AppendLine($"      <cbc:RegistrationName>{Escape(emisor.RazonSocial)}</cbc:RegistrationName>");
        sb.AppendLine($"      <cbc:CompanyID>{Escape(emisor.Codigo)}</cbc:CompanyID>");
        sb.AppendLine("      <cac:TaxScheme><cbc:ID>01</cbc:ID><cbc:Name>IVA</cbc:Name></cac:TaxScheme>");
        sb.AppendLine("    </cac:PartyTaxScheme>");
        sb.AppendLine("  </cac:SenderParty>");
        sb.AppendLine("  <cac:ReceiverParty>");
        sb.AppendLine("    <cac:PartyTaxScheme>");
        sb.AppendLine($"      <cbc:RegistrationName>{Escape(cliente.RazonSocial)}</cbc:RegistrationName>");
        sb.AppendLine($"      <cbc:CompanyID>{Escape(cliente.Codigo)}</cbc:CompanyID>");
        sb.AppendLine("      <cac:TaxScheme><cbc:ID>01</cbc:ID><cbc:Name>IVA</cbc:Name></cac:TaxScheme>");
        sb.AppendLine("    </cac:PartyTaxScheme>");
        sb.AppendLine("  </cac:ReceiverParty>");
        sb.AppendLine("</AttachedDocument>");
        return sb.ToString();
    }

    private static string Escape(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
