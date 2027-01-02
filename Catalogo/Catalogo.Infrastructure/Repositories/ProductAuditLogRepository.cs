using Catalogo.Domain.Entities;
using Catalogo.Domain.Repositories;
using Catalogo.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Catalogo.Infrastructure.Repositories;

public sealed class ProductAuditLogRepository : IProductAuditLogRepository
{
    private readonly CatalogoDbContext _dbContext;

    public ProductAuditLogRepository(CatalogoDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(ProductAuditLog log, CancellationToken cancellationToken = default)
    {
        _dbContext.ProductAuditLogs.Add(log);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProductAuditLog>> GetByProductIdAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.ProductAuditLogs
            .AsNoTracking()
            .Where(log => log.ProductId == productId)
            .OrderByDescending(log => log.ChangedAtUtc)
            .ToListAsync(cancellationToken);
    }
}
