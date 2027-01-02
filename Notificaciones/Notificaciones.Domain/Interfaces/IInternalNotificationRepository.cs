using Notificaciones.Domain.Entities;

namespace Notificaciones.Domain.Interfaces;

public interface IInternalNotificationRepository
{
    Task AddAsync(InternalNotification notification, CancellationToken cancellationToken = default);
    Task<InternalNotification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InternalNotification>> ListForAdministratorsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlySet<Guid>> GetReadNotificationIdsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> HasReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default);
    Task AddReadAsync(InternalNotificationRead read, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
