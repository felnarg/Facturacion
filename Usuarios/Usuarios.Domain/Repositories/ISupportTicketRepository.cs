using Usuarios.Domain.Entities;

namespace Usuarios.Domain.Repositories;

public interface ISupportTicketRepository
{
    Task<SupportTicket?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SupportTicket>> ListAsync(
        Guid? userId,
        string? status,
        CancellationToken cancellationToken = default);
    Task<int> CountForCurrentTenantAsync(CancellationToken cancellationToken = default);
    Task AddAsync(SupportTicket ticket, CancellationToken cancellationToken = default);
    Task UpdateAsync(SupportTicket ticket, CancellationToken cancellationToken = default);
}
