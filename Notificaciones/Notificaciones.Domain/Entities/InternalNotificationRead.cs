using Facturacion.Shared.Tenant;

namespace Notificaciones.Domain.Entities;

public class InternalNotificationRead : ITenantEntity
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public Guid NotificationId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime ReadAtUtc { get; private set; }

    private InternalNotificationRead()
    {
    }

    public InternalNotificationRead(Guid notificationId, Guid userId)
    {
        if (notificationId == Guid.Empty)
        {
            throw new ArgumentException("La notificación es obligatoria.", nameof(notificationId));
        }

        if (userId == Guid.Empty)
        {
            throw new ArgumentException("El usuario es obligatorio.", nameof(userId));
        }

        Id = Guid.NewGuid();
        NotificationId = notificationId;
        UserId = userId;
        ReadAtUtc = DateTime.UtcNow;
    }

    public void AssignTenant(string tenantId)
    {
        TenantId = tenantId;
    }
}
