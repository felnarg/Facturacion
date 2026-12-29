using Facturacion.Shared.Tenant;

namespace Facturacion.Shared.Events;

public static class IntegrationEventTenantExtensions
{
    public static T WithTenant<T>(this T integrationEvent, ITenantContext tenantContext)
        where T : IntegrationEvent
    {
        var tenantId = tenantContext.HasTenant
            ? tenantContext.TenantId
            : TenantDefaults.DefaultTenantId;

        return integrationEvent with
        {
            TenantId = tenantId,
            SucursalId = tenantContext.SucursalId ?? TenantDefaults.DefaultSucursalId
        };
    }

    public static void ApplyTo(this IntegrationEvent integrationEvent, ITenantContext tenantContext)
    {
        var tenantId = integrationEvent.TenantId is { Length: > 0 }
            ? integrationEvent.TenantId
            : TenantDefaults.DefaultTenantId;

        tenantContext.Set(tenantId, integrationEvent.SucursalId ?? TenantDefaults.DefaultSucursalId);
    }
}
