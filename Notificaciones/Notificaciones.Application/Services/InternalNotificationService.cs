using Facturacion.Shared.Events;
using Facturacion.Shared.Tenant;
using Facturacion.Shared.Time;
using Notificaciones.Application.Abstractions;
using Notificaciones.Application.DTOs;
using Notificaciones.Domain.Entities;
using Notificaciones.Domain.Interfaces;

namespace Notificaciones.Application.Services;

public sealed class InternalNotificationService : IInternalNotificationService
{
    private readonly IInternalNotificationRepository _repository;
    private readonly ITenantContext _tenantContext;

    public InternalNotificationService(
        IInternalNotificationRepository repository,
        ITenantContext tenantContext)
    {
        _repository = repository;
        _tenantContext = tenantContext;
    }

    public async Task CreateNegativeStockWarningAsync(
        NegativeStockDetected evento,
        CancellationToken cancellationToken = default)
    {
        if (evento is not { SaleId: var saleId, ProductId: var productId } ||
            saleId == Guid.Empty ||
            productId == Guid.Empty)
        {
            return;
        }

        evento.ApplyTo(_tenantContext);

        var productLabel = evento.ProductName is { Length: > 0 }
            ? evento.ProductName
            : evento.ProductId.ToString();
        var codeLabel = evento.ProductCode is { Length: > 0 } ? evento.ProductCode : "sin código";
        var colombiaNow = ColombiaTime.FromUtc(evento.OccurredOn == default ? DateTime.UtcNow : evento.OccurredOn);

        var notification = new InternalNotification(
            InternalNotificationTypes.NegativeStock,
            InternalNotificationSeverities.Warning,
            InternalNotificationRoles.StoreManager,
            "Venta con stock negativo",
            $"La venta {evento.SaleId} dejó {productLabel} ({codeLabel}) en stock {evento.ResultingStock}. " +
            $"Stock previo {evento.PreviousStock}, cantidad vendida {evento.SoldQuantity}. " +
            $"Hora Colombia: {colombiaNow:yyyy-MM-dd HH:mm}.",
            evento.SaleId,
            evento.ProductId,
            evento.ProductName,
            evento.ProductCode,
            evento.PreviousStock,
            evento.SoldQuantity,
            evento.ResultingStock,
            DateTime.UtcNow,
            colombiaNow.DateTime);

        await _repository.AddAsync(notification, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
    }

    public async Task<InternalNotificationListDto> ListForCurrentUserAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        if (!InternalNotificationRoles.IsAdministrator(roles) || userId == Guid.Empty)
        {
            return new InternalNotificationListDto([], 0);
        }

        var notifications = await _repository.ListForAdministratorsAsync(cancellationToken);
        var readIds = await _repository.GetReadNotificationIdsAsync(userId, cancellationToken);
        var items = notifications.Select(item => Map(item, readIds.Contains(item.Id))).ToList();
        return new InternalNotificationListDto(items, items.Count(item => !item.IsRead));
    }

    public async Task<int> CountUnreadAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        var list = await ListForCurrentUserAsync(userId, roles, cancellationToken);
        return list.UnreadCount;
    }

    public async Task<bool> MarkAsReadAsync(
        Guid notificationId,
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        if (!InternalNotificationRoles.IsAdministrator(roles) || userId == Guid.Empty)
        {
            return false;
        }

        var notification = await _repository.GetByIdAsync(notificationId, cancellationToken);
        if (notification is null)
        {
            return false;
        }

        if (await _repository.HasReadAsync(notificationId, userId, cancellationToken))
        {
            return true;
        }

        await _repository.AddReadAsync(new InternalNotificationRead(notificationId, userId), cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<int> MarkAllAsReadAsync(
        Guid userId,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        if (!InternalNotificationRoles.IsAdministrator(roles) || userId == Guid.Empty)
        {
            return 0;
        }

        var notifications = await _repository.ListForAdministratorsAsync(cancellationToken);
        var readIds = await _repository.GetReadNotificationIdsAsync(userId, cancellationToken);
        var pending = notifications.Where(item => !readIds.Contains(item.Id)).ToList();
        foreach (var notification in pending)
        {
            await _repository.AddReadAsync(new InternalNotificationRead(notification.Id, userId), cancellationToken);
        }

        if (pending.Count > 0)
        {
            await _repository.SaveChangesAsync(cancellationToken);
        }

        return pending.Count;
    }

    private static InternalNotificationDto Map(InternalNotification notification, bool isRead)
    {
        return new InternalNotificationDto(
            notification.Id,
            notification.Type,
            notification.Severity,
            notification.TargetRole,
            notification.Title,
            notification.Message,
            notification.SaleId,
            notification.ProductId,
            notification.ProductName,
            notification.ProductCode,
            notification.PreviousStock,
            notification.SoldQuantity,
            notification.ResultingStock,
            notification.CreatedAtUtc,
            notification.OccurredAtColombia,
            isRead);
    }
}
