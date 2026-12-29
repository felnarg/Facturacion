using System.IdentityModel.Tokens.Jwt;
using Facturacion.Shared.Security;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Usuarios.Infrastructure.Auth;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class JwtTokenServiceTests
{
    [Test]
    public void GenerateToken_IncludesTenantAndSucursalClaims()
    {
        var options = Options.Create(new Usuarios.Infrastructure.Auth.JwtOptions
        {
            Key = "local-dev-jwt-signing-key-32bytes",
            Issuer = "Facturacion.IAM",
            Audience = "Facturacion.Clients",
            ExpirationMinutes = 30
        });
        var service = new JwtTokenService(options);

        var token = service.GenerateToken(
            Guid.NewGuid(),
            "admin@zupply.com",
            "Administrador",
            ["superadmin"],
            ["users.read"],
            "9001234567",
            "001");

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Multiple(() =>
        {
            Assert.That(jwt.Claims.First(c => c.Type == JwtClaimNames.TenantId).Value, Is.EqualTo("9001234567"));
            Assert.That(jwt.Claims.First(c => c.Type == JwtClaimNames.SucursalId).Value, Is.EqualTo("001"));
            Assert.That(jwt.Claims.Any(c => c.Type == "role" && c.Value == "superadmin"), Is.True);
        });
    }
}
