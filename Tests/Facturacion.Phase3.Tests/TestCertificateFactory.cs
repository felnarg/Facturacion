using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Facturacion.Phase3.Tests;

internal static class TestCertificateFactory
{
    public static X509Certificate2 Create(string subject = "CN=Zupply Test")
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(subject, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        return new X509Certificate2(certificate.Export(X509ContentType.Pfx, "test"), "test", X509KeyStorageFlags.Exportable);
    }

    public static (string Base64Pfx, string Password) CreatePfx()
    {
        using var cert = Create();
        return (Convert.ToBase64String(cert.Export(X509ContentType.Pfx, "test")), "test");
    }
}
