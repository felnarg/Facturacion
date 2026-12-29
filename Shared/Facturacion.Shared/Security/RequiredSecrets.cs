using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Facturacion.Shared.Security;

public static class RequiredSecrets
{
    public static void ValidateApi(
        IConfiguration configuration,
        IHostEnvironment environment,
        bool requireRabbitMq = true,
        bool requireCertificateEncryption = false)
    {
        var missing = new List<string>();

        Require(configuration, missing, "ConnectionStrings:DefaultConnection", "ConnectionStrings__DefaultConnection");
        Require(configuration, missing, "Jwt:Key", "Jwt__Key");
        Require(configuration, missing, "Jwt:Issuer", "Jwt__Issuer");
        Require(configuration, missing, "Jwt:Audience", "Jwt__Audience");

        if (requireRabbitMq)
        {
            Require(configuration, missing, "RabbitMQ:Password", "RabbitMQ__Password");
            Require(configuration, missing, "RabbitMQ:UserName", "RabbitMQ__UserName");
        }

        if (requireCertificateEncryption)
        {
            Require(configuration, missing, "Encryption:CertificateKey", "Encryption__CertificateKey");
        }

        ThrowIfMissing(missing, environment);
        EnsureJwtKeyLength(configuration["Jwt:Key"]);
        if (requireCertificateEncryption)
        {
            EnsureCertificateKey(configuration["Encryption:CertificateKey"]);
        }
    }

    public static void ValidateGateway(IConfiguration configuration, IHostEnvironment environment)
    {
        var missing = new List<string>();
        Require(configuration, missing, "Jwt:Key", "Jwt__Key");
        Require(configuration, missing, "Jwt:Issuer", "Jwt__Issuer");
        Require(configuration, missing, "Jwt:Audience", "Jwt__Audience");
        ThrowIfMissing(missing, environment);
        EnsureJwtKeyLength(configuration["Jwt:Key"]);
    }

    private static void Require(IConfiguration configuration, List<string> missing, string key, string envName)
    {
        if (configuration[key] is not { Length: > 0 })
        {
            missing.Add($"{key} ({envName})");
        }
    }

    private static void ThrowIfMissing(List<string> missing, IHostEnvironment environment)
    {
        if (missing.Count == 0)
        {
            return;
        }

        var names = string.Join(", ", missing);
        if (environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                $"Faltan secretos de configuración: {names}. Copia .env.example a .env o exporta las variables.");
        }

        throw new InvalidOperationException(
            $"Faltan secretos obligatorios en un entorno no Development: {names}.");
    }

    private static void EnsureJwtKeyLength(string? key)
    {
        if (key is not { Length: >= 32 })
        {
            throw new InvalidOperationException("Jwt:Key debe tener al menos 32 caracteres.");
        }
    }

    private static void EnsureCertificateKey(string? key)
    {
        if (key is not { Length: > 0 })
        {
            return;
        }

        try
        {
            var bytes = Convert.FromBase64String(key);
            if (bytes.Length != 32)
            {
                throw new InvalidOperationException("Encryption:CertificateKey debe ser Base64 de 32 bytes (AES-256).");
            }
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("Encryption:CertificateKey debe ser Base64 de 32 bytes (AES-256).");
        }
    }
}
