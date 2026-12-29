using System.Net;
using System.Net.Http.Headers;
using Facturacion.Shared.Security;
using Facturacion.Shared.Tenant;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Usuarios.Infrastructure.Auth;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class JwtEnforcementTests
{
    private const string JwtKey = "local-dev-jwt-signing-key-32bytes";

    [Test]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();

        var response = await client.GetAsync("/secure");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task ProtectedEndpoint_WithValidToken_ExtractsTenantClaims()
    {
        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken());

        var response = await client.GetAsync("/secure");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body, Does.Contain("9001234567"));
            Assert.That(body, Does.Contain("001"));
        });
    }

    [Test]
    public async Task ProtectedEndpoint_WhenHeaderOverridesJwtTenant_ReturnsForbidden()
    {
        await using var app = await CreateAppAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken());
        client.DefaultRequestHeaders.Add("X-Tenant-Id", "8000000000");

        var response = await client.GetAsync("/secure");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    private static async Task<WebApplication> CreateAppAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = JwtKey,
            ["Jwt:Issuer"] = "Facturacion.IAM",
            ["Jwt:Audience"] = "Facturacion.Clients"
        });
        builder.Services.AddFacturacionTenantContext();
        builder.Services.AddFacturacionJwtAuthentication(builder.Configuration);

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseFacturacionTenantContext();
        app.MapGet("/secure", (ITenantContext tenant) => Results.Ok(new
        {
            tenant.TenantId,
            tenant.SucursalId
        }));
        await app.StartAsync();
        return app;
    }

    private static string CreateToken()
    {
        var options = Options.Create(new Usuarios.Infrastructure.Auth.JwtOptions
        {
            Key = JwtKey,
            Issuer = "Facturacion.IAM",
            Audience = "Facturacion.Clients",
            ExpirationMinutes = 30
        });
        return new JwtTokenService(options).GenerateToken(
            Guid.NewGuid(),
            "admin@zupply.com",
            "Administrador",
            ["superadmin"],
            ["catalog.read"],
            "9001234567",
            "001");
    }
}
