namespace Facturacion.Shared.Tenant;

public interface ITenantEntity
{
    string TenantId { get; }
    void AssignTenant(string tenantId);
}

public interface ISucursalEntity : ITenantEntity
{
    string SucursalId { get; }
    void AssignSucursal(string sucursalId);
}
