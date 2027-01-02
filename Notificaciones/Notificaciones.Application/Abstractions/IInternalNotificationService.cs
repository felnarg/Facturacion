using Facturacion.Shared.Events;
using Notificaciones.Application.DTOs;

namespace Notificaciones.Application.Abstractions;

public interface IInternalNotificationService
{
    Task CreateNegativeStockWarningAsync(NegativeStockDetected evento, CancellationToken cancellationToken = default);
    Task<InternalNotificationListDto> ListForCurrentUserAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);
    Task<int> CountUnreadAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);
    Task<bool> MarkAsReadAsync(
        Guid notificationId,
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default);
}
