using System.Security.Cryptography;
using Facturacion.Shared.Crypto;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class CertificateProtectionTests
{
    private const string Key = "MDEyMzQ1Njc4OWFiY2RlZjAxMjM0NTY3ODlhYmNkZWY=";

    [Test]
    public void Protect_And_Unprotect_RoundTrip_RestoresPlaintext()
    {
        var protector = AesGcmSecretProtector.FromBase64(Key);
        const string certificate = "MIIKCERTIFICADO_P12_BASE64";
        const string password = "clave-del-certificado";

        var protectedCertificate = protector.Protect(certificate);
        var protectedPassword = protector.Protect(password);

        Assert.Multiple(() =>
        {
            Assert.That(protector.IsProtected(protectedCertificate), Is.True);
            Assert.That(protectedCertificate, Does.Not.Contain(certificate));
            Assert.That(protector.Unprotect(protectedCertificate), Is.EqualTo(certificate));
            Assert.That(protector.Unprotect(protectedPassword), Is.EqualTo(password));
        });
    }

    [Test]
    public void Unprotect_WhenPayloadIsTampered_ThrowsCryptographicException()
    {
        var protector = AesGcmSecretProtector.FromBase64(Key);
        var protectedValue = protector.Protect("secreto-dian");
        var tampered = protectedValue[..^2] + "aa";

        Assert.That(() => protector.Unprotect(tampered), Throws.InstanceOf<CryptographicException>());
    }

    [Test]
    public void Unprotect_WithPreviousKey_AllowsRotation()
    {
        const string previousKey = "YWJjZGVmZ2hpamtsbW5vcHFyc3R1dnd4eXoxMjM0NTY=";
        var oldProtector = AesGcmSecretProtector.FromBase64(previousKey, "k0");
        var rotated = AesGcmSecretProtector.FromBase64(Key, "k1", previousKey, "k0");
        var cipher = oldProtector.Protect("certificado-rotado");

        Assert.That(rotated.Unprotect(cipher), Is.EqualTo("certificado-rotado"));
    }
}
