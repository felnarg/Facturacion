using System.Security.Claims;
using Facturacion.Shared.Security;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class TenantClaimReaderTests
{
    [Test]
    public void TryRead_WhenJwtContainsTenantAndSucursal_ExtractsClaims()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(JwtClaimNames.TenantId, "9001234567"),
            new Claim(JwtClaimNames.SucursalId, "001")
        ], authenticationType: "Bearer"));

        var found = TenantClaimReader.TryRead(principal, out var tenantId, out var sucursalId);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.True);
            Assert.That(tenantId, Is.EqualTo("9001234567"));
            Assert.That(sucursalId, Is.EqualTo("001"));
        });
    }

    [Test]
    public void TryRead_WhenTenantClaimIsMissing_ReturnsFalse()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, "admin")
        ], authenticationType: "Bearer"));

        var found = TenantClaimReader.TryRead(principal, out var tenantId, out _);

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.False);
            Assert.That(tenantId, Is.Empty);
        });
    }

    [Test]
    public void HeaderAttemptsOverride_WhenHeaderDiffersFromJwt_ReturnsTrue()
    {
        Assert.That(TenantClaimReader.HeaderAttemptsOverride("9999999999", "9001234567"), Is.True);
    }
}
