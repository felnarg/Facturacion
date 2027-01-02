using Facturacion.Shared.Tenant;

namespace Catalogo.Domain.Entities;

public class ProductAuditLog : ITenantEntity
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public Guid ProductId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string ChangedBy { get; private set; } = string.Empty;
    public DateTime ChangedAtUtc { get; private set; }
    public string ChangesJson { get; private set; } = "[]";

    private ProductAuditLog()
    {
    }

    public ProductAuditLog(
        Guid productId,
        string action,
        string changedBy,
        string changesJson)
    {
        if (productId == Guid.Empty)
        {
            throw new ArgumentException("El producto es obligatorio.", nameof(productId));
        }

        if (string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("La acción de auditoría es obligatoria.", nameof(action));
        }

        Id = Guid.NewGuid();
        ProductId = productId;
        Action = action.Trim();
        ChangedBy = string.IsNullOrWhiteSpace(changedBy) ? "sistema" : changedBy.Trim();
        ChangedAtUtc = DateTime.UtcNow;
        ChangesJson = string.IsNullOrWhiteSpace(changesJson) ? "[]" : changesJson;
    }

    public void AssignTenant(string tenantId)
    {
        TenantId = tenantId;
    }
}
