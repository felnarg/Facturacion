using Facturacion.Shared.Security;
using Microsoft.AspNetCore.Http;

namespace Facturacion.Shared.Tenant;

/// <summary>
/// Extrae TenantId y SucursalId exclusivamente de los claims JWT autenticados.
/// Los encabezados del cliente no pueden sustituir el tenant del token.
/// </summary>
public sealed class TenantContextMiddleware
{
    public const string TenantHeaderName = "X-Tenant-Id";
    public const string SucursalHeaderName = "X-Sucursal-Id";

    private readonly RequestDelegate _next;

    public TenantContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        if (context.User is { Identity.IsAuthenticated: true })
        {
            if (!TenantClaimReader.TryRead(context.User, out var tenantId, out var sucursalId))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { message = "El token no contiene tenant_id." });
                return;
            }

            var headerTenant = context.Request.Headers[TenantHeaderName].FirstOrDefault();
            if (TenantClaimReader.HeaderAttemptsOverride(headerTenant, tenantId))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { message = "El encabezado de tenant no puede anular el claim del JWT." });
                return;
            }

            tenantContext.Set(tenantId, sucursalId);
        }

        await _next(context);
    }
}
