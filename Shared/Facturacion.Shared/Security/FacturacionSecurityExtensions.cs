using System.Text;
using Facturacion.Shared.Crypto;
using Facturacion.Shared.Tenant;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Facturacion.Shared.Security;

public static class FacturacionSecurityExtensions
{
    public static IServiceCollection AddFacturacionTenantContext(this IServiceCollection services)
    {
        services.AddSingleton<ITenantContext, TenantContext>();
        return services;
    }

    public static IServiceCollection AddFacturacionJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        if (jwt.Key is not { Length: >= 32 })
        {
            throw new InvalidOperationException("La configuración Jwt:Key es obligatoria y debe tener al menos 32 caracteres.");
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        return services;
    }

    public static IServiceCollection AddFacturacionCertificateProtection(this IServiceCollection services, IConfiguration configuration)
    {
        var currentKey = configuration["Encryption:CertificateKey"];
        if (currentKey is not { Length: > 0 })
        {
            throw new InvalidOperationException("Encryption:CertificateKey es obligatorio.");
        }

        var currentKeyId = configuration["Encryption:CertificateKeyId"] ?? "k1";
        var previousKey = configuration["Encryption:PreviousCertificateKey"];
        var previousKeyId = configuration["Encryption:PreviousCertificateKeyId"] ?? "k0";

        services.AddSingleton<ISecretProtector>(_ =>
            AesGcmSecretProtector.FromBase64(currentKey, currentKeyId, previousKey, previousKeyId));

        return services;
    }

    public static IApplicationBuilder UseFacturacionTenantContext(this IApplicationBuilder app)
    {
        return app.UseMiddleware<TenantContextMiddleware>();
    }
}
