using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;
using FacturacionElectronica.Domain.Exceptions;

namespace FacturacionElectronica.Infrastructure.Services;

/// <summary>
/// Firma enveloped XAdES-EPES exigida por la DIAN (política v2, RSA-SHA256, SHA-256).
/// </summary>
public static class XadesEpesSigner
{
    public const string PolicyUrl = "https://facturaelectronica.dian.gov.co/politicadefirma/v2/politicadefirmav2.pdf";
    public const string PolicyHashBase64 = "dMoMvtcG5aIzgYo0tIsSQeVJBDnUnfSOfBpxXrmor0Y=";
    public const string DigestSha256 = "http://www.w3.org/2001/04/xmlenc#sha256";
    public const string SignatureRsaSha256 = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256";
    public const string C14N = "http://www.w3.org/TR/2001/REC-xml-c14n-20010315";
    public const string Enveloped = "http://www.w3.org/2000/09/xmldsig#enveloped-signature";
    public const string SignedPropertiesType = "http://uri.etsi.org/01903#SignedProperties";

    public static string Sign(string xmlContent, X509Certificate2 certificate)
    {
        if (xmlContent is not { Length: > 0 })
        {
            throw new CertificateException("El XML a firmar está vacío.");
        }

        if (certificate is not { HasPrivateKey: true })
        {
            throw new CertificateException("El certificado de firma no tiene clave privada.");
        }

        var rsa = certificate.GetRSAPrivateKey()
            ?? throw new CertificateException("El certificado de firma no tiene clave RSA.");

        var xmlDoc = new XmlDocument { PreserveWhitespace = true };
        xmlDoc.LoadXml(xmlContent);

        var signatureId = "xmldsig-" + Guid.NewGuid().ToString("N");
        var keyInfoId = signatureId + "-KeyInfo";
        var signedPropsId = signatureId + "-signedprops";
        var referenceId = signatureId + "-ref0";

        var signature = BuildSignatureSkeleton(xmlDoc, certificate, signatureId, keyInfoId, signedPropsId, referenceId);
        InsertSignature(xmlDoc, signature);

        var ns = CreateNs(xmlDoc);
        var documentDigest = ComputeDocumentDigest(xmlDoc);
        SetDigestById(xmlDoc, ns, referenceId, documentDigest);

        var keyInfoNode = xmlDoc.SelectSingleNode($"//*[@Id='{keyInfoId}']", ns)
            ?? throw new CertificateException("No se encontró KeyInfo para calcular el digest.");
        SetDigest(xmlDoc, ns, $"#{keyInfoId}", ComputeNodeDigest(keyInfoNode));

        var signedPropsNode = xmlDoc.SelectSingleNode($"//*[@Id='{signedPropsId}']", ns)
            ?? throw new CertificateException("No se encontró SignedProperties para calcular el digest.");
        SetDigest(xmlDoc, ns, $"#{signedPropsId}", ComputeNodeDigest(signedPropsNode));

        var signedInfo = xmlDoc.SelectSingleNode("//ds:Signature/ds:SignedInfo", ns)
            ?? throw new CertificateException("No se encontró SignedInfo.");
        var signedInfoCanonical = Canonicalize(signedInfo);
        var signatureValue = rsa.SignData(signedInfoCanonical, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        var signatureValueNode = xmlDoc.SelectSingleNode("//ds:Signature/ds:SignatureValue", ns)
            ?? throw new CertificateException("No se encontró SignatureValue.");
        signatureValueNode.InnerText = Convert.ToBase64String(signatureValue);

        using var sw = new StringWriter();
        using var xw = XmlWriter.Create(sw, new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(false),
            OmitXmlDeclaration = false,
            Indent = false
        });
        xmlDoc.Save(xw);
        return sw.ToString();
    }

    public static bool Verify(string signedXml, X509Certificate2 certificate)
    {
        var xmlDoc = new XmlDocument { PreserveWhitespace = true };
        xmlDoc.LoadXml(signedXml);
        var ns = CreateNs(xmlDoc);

        var signatureNode = xmlDoc.SelectSingleNode("//ds:Signature", ns) as XmlElement;
        if (signatureNode is null)
        {
            return false;
        }

        var rsa = certificate.GetRSAPublicKey();
        if (rsa is null)
        {
            return false;
        }

        var signedInfo = xmlDoc.SelectSingleNode("//ds:Signature/ds:SignedInfo", ns);
        var signatureValue = xmlDoc.SelectSingleNode("//ds:Signature/ds:SignatureValue", ns)?.InnerText;
        if (signedInfo is null || signatureValue is not { Length: > 0 })
        {
            return false;
        }

        return rsa.VerifyData(
            Canonicalize(signedInfo),
            Convert.FromBase64String(signatureValue),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
    }

    private static XmlElement BuildSignatureSkeleton(
        XmlDocument xmlDoc,
        X509Certificate2 certificate,
        string signatureId,
        string keyInfoId,
        string signedPropsId,
        string referenceId)
    {
        const string ds = "http://www.w3.org/2000/09/xmldsig#";
        const string xades = "http://uri.etsi.org/01903/v1.3.2#";

        var signature = xmlDoc.CreateElement("ds", "Signature", ds);
        signature.SetAttribute("Id", signatureId);

        var signedInfo = xmlDoc.CreateElement("ds", "SignedInfo", ds);
        var c14n = xmlDoc.CreateElement("ds", "CanonicalizationMethod", ds);
        c14n.SetAttribute("Algorithm", C14N);
        signedInfo.AppendChild(c14n);

        var sigMethod = xmlDoc.CreateElement("ds", "SignatureMethod", ds);
        sigMethod.SetAttribute("Algorithm", SignatureRsaSha256);
        signedInfo.AppendChild(sigMethod);

        signedInfo.AppendChild(CreateReference(xmlDoc, ds, "#" + string.Empty, DigestSha256, referenceId, includeEnveloped: true));
        signedInfo.AppendChild(CreateReference(xmlDoc, ds, "#" + keyInfoId, DigestSha256, null, includeEnveloped: false));
        var propsRef = CreateReference(xmlDoc, ds, "#" + signedPropsId, DigestSha256, null, includeEnveloped: false);
        propsRef.SetAttribute("Type", SignedPropertiesType);
        signedInfo.AppendChild(propsRef);
        signature.AppendChild(signedInfo);

        var signatureValue = xmlDoc.CreateElement("ds", "SignatureValue", ds);
        signatureValue.InnerText = "SIGNATURE_VALUE_PLACEHOLDER";
        signature.AppendChild(signatureValue);

        var keyInfo = xmlDoc.CreateElement("ds", "KeyInfo", ds);
        keyInfo.SetAttribute("Id", keyInfoId);
        var x509Data = xmlDoc.CreateElement("ds", "X509Data", ds);
        var x509Cert = xmlDoc.CreateElement("ds", "X509Certificate", ds);
        x509Cert.InnerText = Convert.ToBase64String(certificate.RawData);
        x509Data.AppendChild(x509Cert);
        keyInfo.AppendChild(x509Data);
        signature.AppendChild(keyInfo);

        var obj = xmlDoc.CreateElement("ds", "Object", ds);
        var qualifying = xmlDoc.CreateElement("xades", "QualifyingProperties", xades);
        qualifying.SetAttribute("Target", "#" + signatureId);

        var signedProperties = xmlDoc.CreateElement("xades", "SignedProperties", xades);
        signedProperties.SetAttribute("Id", signedPropsId);

        var signedSignatureProperties = xmlDoc.CreateElement("xades", "SignedSignatureProperties", xades);
        var signingTime = xmlDoc.CreateElement("xades", "SigningTime", xades);
        signingTime.InnerText = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        signedSignatureProperties.AppendChild(signingTime);

        var signingCertificate = xmlDoc.CreateElement("xades", "SigningCertificate", xades);
        var cert = xmlDoc.CreateElement("xades", "Cert", xades);
        var certDigest = xmlDoc.CreateElement("xades", "CertDigest", xades);
        var digestMethod = xmlDoc.CreateElement("ds", "DigestMethod", ds);
        digestMethod.SetAttribute("Algorithm", DigestSha256);
        var digestValue = xmlDoc.CreateElement("ds", "DigestValue", ds);
        digestValue.InnerText = Convert.ToBase64String(SHA256.HashData(certificate.RawData));
        certDigest.AppendChild(digestMethod);
        certDigest.AppendChild(digestValue);
        cert.AppendChild(certDigest);

        var issuerSerial = xmlDoc.CreateElement("xades", "IssuerSerial", xades);
        var issuerName = xmlDoc.CreateElement("ds", "X509IssuerName", ds);
        issuerName.InnerText = certificate.Issuer;
        var serial = xmlDoc.CreateElement("ds", "X509SerialNumber", ds);
        serial.InnerText = ToDecimalSerial(certificate.SerialNumber);
        issuerSerial.AppendChild(issuerName);
        issuerSerial.AppendChild(serial);
        cert.AppendChild(issuerSerial);
        signingCertificate.AppendChild(cert);
        signedSignatureProperties.AppendChild(signingCertificate);

        var policyIdentifier = xmlDoc.CreateElement("xades", "SignaturePolicyIdentifier", xades);
        var policyId = xmlDoc.CreateElement("xades", "SignaturePolicyId", xades);
        var sigPolicyId = xmlDoc.CreateElement("xades", "SigPolicyId", xades);
        var identifier = xmlDoc.CreateElement("xades", "Identifier", xades);
        identifier.InnerText = PolicyUrl;
        sigPolicyId.AppendChild(identifier);
        policyId.AppendChild(sigPolicyId);
        var policyHash = xmlDoc.CreateElement("xades", "SigPolicyHash", xades);
        var policyDigestMethod = xmlDoc.CreateElement("ds", "DigestMethod", ds);
        policyDigestMethod.SetAttribute("Algorithm", DigestSha256);
        var policyDigestValue = xmlDoc.CreateElement("ds", "DigestValue", ds);
        policyDigestValue.InnerText = PolicyHashBase64;
        policyHash.AppendChild(policyDigestMethod);
        policyHash.AppendChild(policyDigestValue);
        policyId.AppendChild(policyHash);
        policyIdentifier.AppendChild(policyId);
        signedSignatureProperties.AppendChild(policyIdentifier);

        var signerRole = xmlDoc.CreateElement("xades", "SignerRole", xades);
        var claimedRoles = xmlDoc.CreateElement("xades", "ClaimedRoles", xades);
        var claimedRole = xmlDoc.CreateElement("xades", "ClaimedRole", xades);
        claimedRole.InnerText = "supplier";
        claimedRoles.AppendChild(claimedRole);
        signerRole.AppendChild(claimedRoles);
        signedSignatureProperties.AppendChild(signerRole);

        signedProperties.AppendChild(signedSignatureProperties);
        qualifying.AppendChild(signedProperties);
        obj.AppendChild(qualifying);
        signature.AppendChild(obj);
        return signature;
    }

    private static XmlElement CreateReference(
        XmlDocument xmlDoc,
        string ds,
        string uri,
        string digestMethod,
        string? id,
        bool includeEnveloped)
    {
        var reference = xmlDoc.CreateElement("ds", "Reference", ds);
        if (id is { Length: > 0 })
        {
            reference.SetAttribute("Id", id);
        }

        reference.SetAttribute("URI", uri == "#" ? string.Empty : uri);

        if (includeEnveloped)
        {
            var transforms = xmlDoc.CreateElement("ds", "Transforms", ds);
            var transform = xmlDoc.CreateElement("ds", "Transform", ds);
            transform.SetAttribute("Algorithm", Enveloped);
            transforms.AppendChild(transform);
            reference.AppendChild(transforms);
        }

        var method = xmlDoc.CreateElement("ds", "DigestMethod", ds);
        method.SetAttribute("Algorithm", digestMethod);
        reference.AppendChild(method);
        var value = xmlDoc.CreateElement("ds", "DigestValue", ds);
        value.InnerText = "DIGEST_PLACEHOLDER";
        reference.AppendChild(value);
        return reference;
    }

    private static void InsertSignature(XmlDocument xmlDoc, XmlElement signature)
    {
        var ns = CreateNs(xmlDoc);
        var extensionContent = xmlDoc.SelectSingleNode(
            "//ext:UBLExtensions/ext:UBLExtension[2]/ext:ExtensionContent", ns);

        if (extensionContent is null)
        {
            xmlDoc.DocumentElement!.AppendChild(xmlDoc.ImportNode(signature, true));
            return;
        }

        extensionContent.RemoveAll();
        extensionContent.AppendChild(xmlDoc.ImportNode(signature, true));
    }

    private static string ComputeDocumentDigest(XmlDocument xmlDoc)
    {
        var clone = (XmlDocument)xmlDoc.CloneNode(true);
        var ns = CreateNs(clone);
        var signature = clone.SelectSingleNode("//ds:Signature", ns);
        signature?.ParentNode?.RemoveChild(signature);
        return Convert.ToBase64String(SHA256.HashData(Canonicalize(clone)));
    }

    private static string ComputeNodeDigest(XmlNode node)
    {
        return Convert.ToBase64String(SHA256.HashData(Canonicalize(node)));
    }

    private static byte[] Canonicalize(XmlNode node)
    {
        var transform = new XmlDsigC14NTransform();
        var document = new XmlDocument { PreserveWhitespace = true };
        if (node is XmlDocument xmlDocument)
        {
            document.LoadXml(xmlDocument.OuterXml);
        }
        else
        {
            document.LoadXml(node.OuterXml);
        }

        transform.LoadInput(document);
        using var stream = (Stream)transform.GetOutput(typeof(Stream));
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    private static void SetDigest(XmlDocument xmlDoc, XmlNamespaceManager ns, string uri, string digest)
    {
        var reference = xmlDoc.SelectSingleNode($"//ds:Signature/ds:SignedInfo/ds:Reference[@URI='{uri}']", ns)
            ?? throw new CertificateException($"No se encontró la referencia de firma {uri}.");
        var digestValue = reference.SelectSingleNode("ds:DigestValue", ns)
            ?? throw new CertificateException("No se encontró DigestValue.");
        digestValue.InnerText = digest;
    }

    private static void SetDigestById(XmlDocument xmlDoc, XmlNamespaceManager ns, string id, string digest)
    {
        var reference = xmlDoc.SelectSingleNode($"//ds:Signature/ds:SignedInfo/ds:Reference[@Id='{id}']", ns)
            ?? throw new CertificateException($"No se encontró la referencia de firma {id}.");
        var digestValue = reference.SelectSingleNode("ds:DigestValue", ns)
            ?? throw new CertificateException("No se encontró DigestValue.");
        digestValue.InnerText = digest;
    }

    private static XmlNamespaceManager CreateNs(XmlDocument xmlDoc)
    {
        var ns = new XmlNamespaceManager(xmlDoc.NameTable);
        ns.AddNamespace("ds", "http://www.w3.org/2000/09/xmldsig#");
        ns.AddNamespace("ext", "urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2");
        ns.AddNamespace("xades", "http://uri.etsi.org/01903/v1.3.2#");
        return ns;
    }

    private static string ToDecimalSerial(string serialHex)
    {
        var cleaned = serialHex.Replace(" ", string.Empty);
        if (cleaned.Length % 2 == 1)
        {
            cleaned = "0" + cleaned;
        }

        var bytes = Convert.FromHexString(cleaned);
        Array.Reverse(bytes);
        var unsigned = new byte[bytes.Length + 1];
        Buffer.BlockCopy(bytes, 0, unsigned, 0, bytes.Length);
        return new BigInteger(unsigned).ToString(CultureInfo.InvariantCulture);
    }
}
