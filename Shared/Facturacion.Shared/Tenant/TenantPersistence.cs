namespace Facturacion.Shared.Tenant;

public static class TenantPersistence
{
    public static string ResolveTenantId(ITenantContext tenantContext)
    {
        return tenantContext.HasTenant ? tenantContext.TenantId : TenantDefaults.DefaultTenantId;
    }

    public static string ResolveSucursalId(ITenantContext tenantContext)
    {
        return tenantContext.SucursalId is { Length: > 0 }
            ? tenantContext.SucursalId
            : TenantDefaults.DefaultSucursalId;
    }

    public static void StampAddedEntities(IEnumerable<object> entities, ITenantContext tenantContext)
    {
        var tenantId = ResolveTenantId(tenantContext);
        var sucursalId = ResolveSucursalId(tenantContext);

        foreach (var entity in entities)
        {
            if (entity is ISucursalEntity sucursalEntity)
            {
                if (sucursalEntity.TenantId is not { Length: > 0 })
                {
                    sucursalEntity.AssignTenant(tenantId);
                }

                if (sucursalEntity.SucursalId is not { Length: > 0 })
                {
                    sucursalEntity.AssignSucursal(sucursalId);
                }

                continue;
            }

            if (entity is ITenantEntity tenantEntity && tenantEntity.TenantId is not { Length: > 0 })
            {
                tenantEntity.AssignTenant(tenantId);
            }
        }
    }
}
