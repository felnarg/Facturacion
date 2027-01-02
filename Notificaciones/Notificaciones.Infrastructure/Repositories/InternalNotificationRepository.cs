using Microsoft.EntityFrameworkCore;
using Notificaciones.Domain.Entities;
using Notificaciones.Domain.Interfaces;
using Notificaciones.Infrastructure.Data;

namespace Notificaciones.Infrastructure.Repositories;

public sealed class InternalNotificationRepository : IInternalNotificationRepository
{
    private readonly NotificacionesDbContext _context;

    public InternalNotificationRepository(NotificacionesDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(InternalNotification notification, CancellationToken cancellationToken = default)
    {
        await _context.InternalNotifications.AddAsync(notification, cancellationToken);
    }

    public Task<InternalNotification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return _context.InternalNotifications.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<InternalNotification>> ListForAdministratorsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _context.InternalNotifications
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<Guid>> GetReadNotificationIdsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var ids = await _context.InternalNotificationReads
            .Where(item => item.UserId == userId)
            .Select(item => item.NotificationId)
            .ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }

    public Task<bool> HasReadAsync(Guid notificationId, Guid userId, CancellationToken cancellationToken = default)
    {
        return _context.InternalNotificationReads.AnyAsync(
            item => item.NotificationId == notificationId && item.UserId == userId,
            cancellationToken);
    }

    public async Task AddReadAsync(InternalNotificationRead read, CancellationToken cancellationToken = default)
    {
        await _context.InternalNotificationReads.AddAsync(read, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
