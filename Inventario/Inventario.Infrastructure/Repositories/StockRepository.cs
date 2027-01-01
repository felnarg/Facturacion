using Inventario.Domain.Entities;
using Inventario.Domain.Repositories;
using Inventario.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Inventario.Infrastructure.Repositories;

public sealed class StockRepository : IStockRepository
{
    private readonly InventarioDbContext _dbContext;

    public StockRepository(InventarioDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Stock?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Stocks.FirstOrDefaultAsync(stock => stock.ProductId == productId, cancellationToken);
    }

    public async Task<IReadOnlyList<Stock>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Stocks.AsNoTracking()
            .OrderBy(stock => stock.ProductId)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Stock stock, CancellationToken cancellationToken = default)
    {
        _dbContext.Stocks.Add(stock);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Stock stock, CancellationToken cancellationToken = default)
    {
        _dbContext.Stocks.Update(stock);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddMovementAsync(StockMovement movement, CancellationToken cancellationToken = default)
    {
        _dbContext.StockMovements.Add(movement);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    // Atomic operations - both changes happen in a single SaveChangesAsync transaction
    public async Task AddStockWithMovementAsync(Stock stock, StockMovement movement, CancellationToken cancellationToken = default)
    {
        _dbContext.Stocks.Add(stock);
        _dbContext.StockMovements.Add(movement);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateStockWithMovementAsync(Stock stock, StockMovement movement, CancellationToken cancellationToken = default)
    {
        _dbContext.Stocks.Update(stock);
        _dbContext.StockMovements.Add(movement);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StockMovement>> GetMovementsAsync(
        Guid? productId,
        DateTime? fromUtc,
        DateTime? toUtc,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.StockMovements.AsNoTracking().AsQueryable();
        if (productId is { } id && id != Guid.Empty)
        {
            query = query.Where(movement => movement.ProductId == id);
        }

        if (fromUtc is { } from)
        {
            query = query.Where(movement => movement.CreatedAtUtc >= from);
        }

        if (toUtc is { } to)
        {
            query = query.Where(movement => movement.CreatedAtUtc <= to);
        }

        var take = limit <= 0 ? 100 : Math.Min(limit, 500);
        return await query
            .OrderByDescending(movement => movement.CreatedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
