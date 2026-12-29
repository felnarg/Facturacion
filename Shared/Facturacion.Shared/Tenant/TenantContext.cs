namespace Facturacion.Shared.Tenant;

/// <summary>
/// Conserva el tenant del request o del consumidor de eventos mediante AsyncLocal,
/// de modo que buses singleton y DbContext scoped vean el mismo valor.
/// </summary>
public sealed class TenantContext : ITenantContext
{
    private static readonly AsyncLocal<TenantState?> Current = new();

    public string TenantId => Current.Value?.TenantId ?? string.Empty;
    public string? SucursalId => Current.Value?.SucursalId;
    public bool HasTenant => TenantId is { Length: > 0 };

    public void Set(string tenantId, string? sucursalId)
    {
        if (tenantId is not { Length: > 0 })
        {
            throw new ArgumentException("El tenant_id es obligatorio.", nameof(tenantId));
        }

        Current.Value = new TenantState(
            tenantId.Trim(),
            string.IsNullOrWhiteSpace(sucursalId) ? null : sucursalId.Trim());
    }

    private sealed record TenantState(string TenantId, string? SucursalId);
}

/// <summary>
/// Contexto usado en migraciones, seed y diseño. Siempre apunta al tenant local por defecto.
/// </summary>
public sealed class DefaultTenantContext : ITenantContext
{
    public static DefaultTenantContext Instance { get; } = new();

    public string TenantId => TenantDefaults.DefaultTenantId;
    public string? SucursalId => TenantDefaults.DefaultSucursalId;
    public bool HasTenant => true;

    public void Set(string tenantId, string? sucursalId)
    {
        // El contexto de diseño no cambia: las migraciones no deben depender de un request HTTP.
    }
}
