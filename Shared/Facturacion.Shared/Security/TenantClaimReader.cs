using System.Security.Claims;
using Facturacion.Shared.Tenant;

namespace Facturacion.Shared.Security;

public static class TenantClaimReader
{
    public static bool TryRead(ClaimsPrincipal? principal, out string tenantId, out string? sucursalId)
    {
        tenantId = string.Empty;
        sucursalId = null;

        if (principal is not { Identity.IsAuthenticated: true })
        {
            return false;
        }

        var tenantClaim = principal.FindFirst(JwtClaimNames.TenantId)?.Value;
        if (tenantClaim is not { Length: > 0 })
        {
            return false;
        }

        tenantId = tenantClaim.Trim();
        var sucursalClaim = principal.FindFirst(JwtClaimNames.SucursalId)?.Value;
        sucursalId = sucursalClaim is { Length: > 0 } ? sucursalClaim.Trim() : null;
        return true;
    }

    public static bool HeaderAttemptsOverride(string? headerTenantId, string jwtTenantId)
    {
        return headerTenantId is { Length: > 0 }
            && !string.Equals(headerTenantId.Trim(), jwtTenantId, StringComparison.Ordinal);
    }
}
