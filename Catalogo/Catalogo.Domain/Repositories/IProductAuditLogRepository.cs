using Catalogo.Domain.Entities;

namespace Catalogo.Domain.Repositories;

public interface IProductAuditLogRepository
{
    Task AddAsync(ProductAuditLog log, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductAuditLog>> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);
}
