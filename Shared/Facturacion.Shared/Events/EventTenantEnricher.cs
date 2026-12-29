using Facturacion.Shared.Tenant;

namespace Facturacion.Shared.Events;

public static class EventTenantEnricher
{
    public static object Enrich(object payload, ITenantContext tenantContext)
    {
        return payload is IntegrationEvent integrationEvent
            ? integrationEvent.WithTenant(tenantContext)
            : payload;
    }
}
