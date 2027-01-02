namespace Notificaciones.Application.DTOs;

public sealed record InternalNotificationListDto(
    IReadOnlyList<InternalNotificationDto> Notifications,
    int UnreadCount);
