using System.Security.Cryptography.X509Certificates;
using Facturacion.Shared.Crypto;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Exceptions;
using FacturacionElectronica.Domain.Interfaces;

namespace FacturacionElectronica.Infrastructure.Services;

public sealed class CertificateMaterializer : ICertificateMaterializer
{
    private readonly ISecretProtector _secretProtector;

    public CertificateMaterializer(ISecretProtector secretProtector)
    {
        _secretProtector = secretProtector;
    }

    public X509Certificate2 Load(Emisor emisor)
    {
        if (emisor is not { CertificadoDigital: { Length: > 0 }, ClaveCertificado: { Length: > 0 } })
        {
            throw new CertificateException("El emisor no tiene certificado digital configurado.");
        }

        try
        {
            var certificadoDigital = _secretProtector.Unprotect(emisor.CertificadoDigital);
            var claveCertificado = _secretProtector.Unprotect(emisor.ClaveCertificado);

            if (certificadoDigital is not { Length: > 0 } ||
                certificadoDigital.Contains("PENDIENTE", StringComparison.OrdinalIgnoreCase) ||
                claveCertificado.Contains("PENDIENTE", StringComparison.OrdinalIgnoreCase))
            {
                throw new CertificateException("El certificado digital del emisor no está configurado o sigue pendiente.");
            }

            var certBytes = Convert.FromBase64String(certificadoDigital);
            var certificate = new X509Certificate2(
                certBytes,
                claveCertificado,
                X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet);

            if (!certificate.HasPrivateKey)
            {
                throw new CertificateException("El certificado digital no contiene clave privada.");
            }

            var now = DateTime.UtcNow;
            if (now < certificate.NotBefore.ToUniversalTime() || now > certificate.NotAfter.ToUniversalTime())
            {
                throw new CertificateException(
                    $"El certificado digital está fuera de vigencia ({certificate.NotBefore:u} - {certificate.NotAfter:u}).");
            }

            if (certificate.GetRSAPrivateKey() is null)
            {
                throw new CertificateException("El certificado digital no tiene una clave RSA utilizable.");
            }

            return certificate;
        }
        catch (CertificateException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new CertificateException("No fue posible cargar el certificado digital del emisor.", ex);
        }
    }
}
