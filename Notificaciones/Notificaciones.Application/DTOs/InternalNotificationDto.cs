namespace Notificaciones.Application.DTOs;

public sealed record InternalNotificationDto(
    Guid InternalNotificationId,
    string NotificationType,
    string Severity,
    string TargetRole,
    string Title,
    string Message,
    Guid? SaleId,
    Guid? ProductId,
    string ProductName,
    string ProductCode,
    int PreviousStock,
    int SoldQuantity,
    int ResultingStock,
    DateTime CreatedAtUtc,
    DateTime OccurredAtColombia,
    bool IsRead);
