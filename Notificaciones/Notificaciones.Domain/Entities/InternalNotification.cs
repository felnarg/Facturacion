using Facturacion.Shared.Tenant;

namespace Notificaciones.Domain.Entities;

public static class InternalNotificationTypes
{
    public const string NegativeStock = "NegativeStock";
}

public static class InternalNotificationSeverities
{
    public const string Warning = "Warning";
    public const string Info = "Info";
}

public static class InternalNotificationRoles
{
    public const string SuperAdmin = "superadmin";
    public const string StoreManager = "store_manager";

    public static bool IsAdministrator(IEnumerable<string> roles)
    {
        return roles.Any(role =>
            string.Equals(role, SuperAdmin, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, StoreManager, StringComparison.OrdinalIgnoreCase));
    }
}

public class InternalNotification : ITenantEntity
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string Type { get; private set; } = InternalNotificationTypes.NegativeStock;
    public string Severity { get; private set; } = InternalNotificationSeverities.Warning;
    public string TargetRole { get; private set; } = InternalNotificationRoles.StoreManager;
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public Guid? SaleId { get; private set; }
    public Guid? ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public string ProductCode { get; private set; } = string.Empty;
    public int PreviousStock { get; private set; }
    public int SoldQuantity { get; private set; }
    public int ResultingStock { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime OccurredAtColombia { get; private set; }

    private InternalNotification()
    {
    }

    public InternalNotification(
        string type,
        string severity,
        string targetRole,
        string title,
        string message,
        Guid? saleId,
        Guid? productId,
        string productName,
        string productCode,
        int previousStock,
        int soldQuantity,
        int resultingStock,
        DateTime createdAtUtc,
        DateTime occurredAtColombia)
    {
        if (title is not { Length: > 0 })
        {
            throw new ArgumentException("El título es obligatorio.", nameof(title));
        }

        if (message is not { Length: > 0 })
        {
            throw new ArgumentException("El mensaje es obligatorio.", nameof(message));
        }

        Id = Guid.NewGuid();
        Type = type;
        Severity = severity;
        TargetRole = targetRole;
        Title = title.Trim();
        Message = message.Trim();
        SaleId = saleId;
        ProductId = productId;
        ProductName = productName?.Trim() ?? string.Empty;
        ProductCode = productCode?.Trim() ?? string.Empty;
        PreviousStock = previousStock;
        SoldQuantity = soldQuantity;
        ResultingStock = resultingStock;
        CreatedAtUtc = createdAtUtc;
        OccurredAtColombia = occurredAtColombia;
    }

    public void AssignTenant(string tenantId)
    {
        TenantId = tenantId;
    }
}
