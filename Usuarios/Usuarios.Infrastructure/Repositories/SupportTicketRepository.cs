using Microsoft.EntityFrameworkCore;
using Usuarios.Domain.Entities;
using Usuarios.Domain.Repositories;
using Usuarios.Infrastructure.Data;

namespace Usuarios.Infrastructure.Repositories;

public sealed class SupportTicketRepository : ISupportTicketRepository
{
    private readonly UsuariosDbContext _dbContext;

    public SupportTicketRepository(UsuariosDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<SupportTicket?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SupportTickets
            .FirstOrDefaultAsync(ticket => ticket.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<SupportTicket>> ListAsync(
        Guid? userId,
        string? status,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.SupportTickets.AsNoTracking().AsQueryable();

        if (userId is { } ownerId && ownerId != Guid.Empty)
        {
            query = query.Where(ticket => ticket.UserId == ownerId);
        }

        if (status is { Length: > 0 })
        {
            query = query.Where(ticket => ticket.Status == status);
        }

        return await query
            .OrderByDescending(ticket => ticket.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountForCurrentTenantAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SupportTickets.CountAsync(cancellationToken);
    }

    public async Task AddAsync(SupportTicket ticket, CancellationToken cancellationToken = default)
    {
        _dbContext.SupportTickets.Add(ticket);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(SupportTicket ticket, CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
