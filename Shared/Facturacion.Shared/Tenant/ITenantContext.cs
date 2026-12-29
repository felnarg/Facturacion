namespace Facturacion.Shared.Tenant;

public interface ITenantContext
{
    string TenantId { get; }
    string? SucursalId { get; }
    bool HasTenant { get; }
    void Set(string tenantId, string? sucursalId);
}
