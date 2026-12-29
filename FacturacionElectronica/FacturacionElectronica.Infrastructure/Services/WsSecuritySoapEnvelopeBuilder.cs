using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;
using FacturacionElectronica.Domain.Exceptions;

namespace FacturacionElectronica.Infrastructure.Services;

public static class WsSecuritySoapEnvelopeBuilder
{
    public const string Soap12 = "http://www.w3.org/2003/05/soap-envelope";
    public const string Wsa = "http://www.w3.org/2005/08/addressing";
    public const string Wsse = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd";
    public const string Wsu = "http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd";
    public const string Ds = "http://www.w3.org/2000/09/xmldsig#";
    public const string ExcC14N = "http://www.w3.org/2001/10/xml-exc-c14n#";
    public const string Wcf = "http://wcf.dian.colombia";

    public static string Build(
        string action,
        string endpoint,
        string bodyInnerXml,
        X509Certificate2 certificate)
    {
        if (certificate is not { HasPrivateKey: true })
        {
            throw new CertificateException("Se requiere el certificado del tenant para firmar el mensaje SOAP.");
        }

        var rsa = certificate.GetRSAPrivateKey()
            ?? throw new CertificateException("El certificado SOAP no tiene clave RSA.");

        var now = DateTime.UtcNow;
        var created = now.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
        var expires = now.AddMinutes(5).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
        var timestampId = "TS-" + Guid.NewGuid().ToString("N");
        var tokenId = "X509-" + Guid.NewGuid().ToString("N");
        var toId = "TO-" + Guid.NewGuid().ToString("N");

        var xml = $"""
            <?xml version="1.0" encoding="utf-8"?>
            <soap:Envelope xmlns:soap="{Soap12}" xmlns:wcf="{Wcf}">
              <soap:Header xmlns:wsa="{Wsa}">
                <wsse:Security xmlns:wsse="{Wsse}" xmlns:wsu="{Wsu}" soap:mustUnderstand="true">
                  <wsu:Timestamp Id="{timestampId}" wsu:Id="{timestampId}">
                    <wsu:Created>{created}</wsu:Created>
                    <wsu:Expires>{expires}</wsu:Expires>
                  </wsu:Timestamp>
                  <wsse:BinarySecurityToken xmlns:wsu="{Wsu}" wsu:Id="{tokenId}" EncodingType="http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-soap-message-security-1.0#Base64Binary" ValueType="http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-x509-token-profile-1.0#X509v3">{Convert.ToBase64String(certificate.RawData)}</wsse:BinarySecurityToken>
                  <ds:Signature xmlns:ds="{Ds}">
                    <ds:SignedInfo>
                      <ds:CanonicalizationMethod Algorithm="{ExcC14N}"/>
                      <ds:SignatureMethod Algorithm="http://www.w3.org/2001/04/xmldsig-more#rsa-sha256"/>
                      <ds:Reference URI="#{timestampId}">
                        <ds:Transforms>
                          <ds:Transform Algorithm="{ExcC14N}"/>
                        </ds:Transforms>
                        <ds:DigestMethod Algorithm="http://www.w3.org/2001/04/xmlenc#sha256"/>
                        <ds:DigestValue>TS_DIGEST</ds:DigestValue>
                      </ds:Reference>
                      <ds:Reference URI="#{toId}">
                        <ds:Transforms>
                          <ds:Transform Algorithm="{ExcC14N}"/>
                        </ds:Transforms>
                        <ds:DigestMethod Algorithm="http://www.w3.org/2001/04/xmlenc#sha256"/>
                        <ds:DigestValue>TO_DIGEST</ds:DigestValue>
                      </ds:Reference>
                    </ds:SignedInfo>
                    <ds:SignatureValue>SIG_PLACEHOLDER</ds:SignatureValue>
                    <ds:KeyInfo>
                      <wsse:SecurityTokenReference>
                        <wsse:Reference URI="#{tokenId}" ValueType="http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-x509-token-profile-1.0#X509v3"/>
                      </wsse:SecurityTokenReference>
                    </ds:KeyInfo>
                  </ds:Signature>
                </wsse:Security>
                <wsa:Action soap:mustUnderstand="1">{action}</wsa:Action>
                <wsa:To xmlns:wsu="{Wsu}" Id="{toId}" wsu:Id="{toId}" soap:mustUnderstand="1">{endpoint}</wsa:To>
              </soap:Header>
              <soap:Body>
                {bodyInnerXml}
              </soap:Body>
            </soap:Envelope>
            """;

        var doc = new XmlDocument { PreserveWhitespace = true };
        doc.LoadXml(xml);
        var ns = CreateNs(doc);

        var timestamp = doc.SelectSingleNode($"//*[@wsu:Id='{timestampId}']", ns)
            ?? throw new InvalidOperationException("No se encontró wsu:Timestamp.");
        var to = doc.SelectSingleNode($"//*[@wsu:Id='{toId}']", ns)
            ?? throw new InvalidOperationException("No se encontró wsa:To.");

        SetDigest(doc, ns, "#" + timestampId, DigestExcC14N(timestamp));
        SetDigest(doc, ns, "#" + toId, DigestExcC14N(to));

        var signedInfo = doc.SelectSingleNode("//ds:SignedInfo", ns)
            ?? throw new InvalidOperationException("No se encontró SignedInfo SOAP.");
        var signature = rsa.SignData(CanonicalizeExclusive(signedInfo), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var signatureValue = doc.SelectSingleNode("//ds:SignatureValue", ns)
            ?? throw new InvalidOperationException("No se encontró SignatureValue SOAP.");
        signatureValue.InnerText = Convert.ToBase64String(signature);

        return doc.OuterXml;
    }

    public static bool VerifyTimestampSignature(string envelopeXml, X509Certificate2 certificate)
    {
        var doc = new XmlDocument { PreserveWhitespace = true };
        doc.LoadXml(envelopeXml);
        var ns = CreateNs(doc);
        var signatureNode = doc.SelectSingleNode("//ds:Signature", ns) as XmlElement;
        if (signatureNode is null)
        {
            return false;
        }

        var rsa = certificate.GetRSAPublicKey();
        if (rsa is null)
        {
            return false;
        }

        var signedInfo = doc.SelectSingleNode("//ds:SignedInfo", ns);
        var signatureValue = doc.SelectSingleNode("//ds:SignatureValue", ns)?.InnerText;
        if (signedInfo is null || signatureValue is not { Length: > 0 })
        {
            return false;
        }

        var timestampRef = doc.SelectSingleNode("//ds:Reference[1]", ns);
        var toRef = doc.SelectSingleNode("//ds:Reference[2]", ns);
        if (timestampRef is null || toRef is null)
        {
            return false;
        }

        var timestampId = timestampRef.Attributes?["URI"]?.Value?.TrimStart('#');
        var toId = toRef.Attributes?["URI"]?.Value?.TrimStart('#');
        var timestamp = doc.SelectSingleNode($"//*[@wsu:Id='{timestampId}' or @Id='{timestampId}']", ns);
        var to = doc.SelectSingleNode($"//*[@wsu:Id='{toId}' or @Id='{toId}']", ns);
        if (timestamp is null || to is null)
        {
            return false;
        }

        var timestampDigest = timestampRef.SelectSingleNode("ds:DigestValue", ns)?.InnerText;
        var toDigest = toRef.SelectSingleNode("ds:DigestValue", ns)?.InnerText;
        if (timestampDigest != DigestExcC14N(timestamp) || toDigest != DigestExcC14N(to))
        {
            return false;
        }

        return rsa.VerifyData(
            CanonicalizeExclusive(signedInfo),
            Convert.FromBase64String(signatureValue),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
    }

    private static void SetDigest(XmlDocument doc, XmlNamespaceManager ns, string uri, string digest)
    {
        var node = doc.SelectSingleNode($"//ds:Reference[@URI='{uri}']/ds:DigestValue", ns)
            ?? throw new InvalidOperationException($"No se encontró digest para {uri}.");
        node.InnerText = digest;
    }

    private static string DigestExcC14N(XmlNode node) =>
        Convert.ToBase64String(SHA256.HashData(CanonicalizeExclusive(node)));

    private static byte[] CanonicalizeExclusive(XmlNode node)
    {
        var transform = new XmlDsigExcC14NTransform();
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml(node.OuterXml);
        transform.LoadInput(document);
        using var stream = (Stream)transform.GetOutput(typeof(Stream));
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    private static XmlNamespaceManager CreateNs(XmlDocument doc)
    {
        var ns = new XmlNamespaceManager(doc.NameTable);
        ns.AddNamespace("soap", Soap12);
        ns.AddNamespace("wsa", Wsa);
        ns.AddNamespace("wsse", Wsse);
        ns.AddNamespace("wsu", Wsu);
        ns.AddNamespace("ds", Ds);
        ns.AddNamespace("wcf", Wcf);
        return ns;
    }
}
