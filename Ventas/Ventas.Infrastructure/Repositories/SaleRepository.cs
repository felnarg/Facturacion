using Facturacion.Shared.Customers;
using Microsoft.EntityFrameworkCore;
using Ventas.Domain.Entities;
using Ventas.Domain.Repositories;
using Ventas.Infrastructure.Data;

namespace Ventas.Infrastructure.Repositories;

public sealed class SaleRepository : ISaleRepository
{
    private readonly VentasDbContext _dbContext;

    public SaleRepository(VentasDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Sale?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Sales
            .Include(sale => sale.Items)
            .Include(sale => sale.Payments)
            .FirstOrDefaultAsync(sale => sale.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Sale>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Sales
            .Include(sale => sale.Items)
            .Include(sale => sale.Payments)
            .OrderByDescending(sale => sale.CreatedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Sale>> GetByCustomerAsync(
        Guid? customerId,
        string? identification,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Sales
            .Include(sale => sale.Items)
            .Include(sale => sale.Payments)
            .AsNoTracking()
            .AsQueryable();

        var normalized = IdentificationNormalizer.Normalize(identification);
        if (customerId is { } id && id != Guid.Empty && normalized.Length > 0)
        {
            query = query.Where(sale =>
                sale.ClienteId == id || sale.CustomerIdentification == normalized);
        }
        else if (customerId is { } onlyId && onlyId != Guid.Empty)
        {
            query = query.Where(sale => sale.ClienteId == onlyId);
        }
        else if (normalized.Length > 0)
        {
            query = query.Where(sale => sale.CustomerIdentification == normalized);
        }
        else
        {
            return [];
        }

        return await query
            .OrderByDescending(sale => sale.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Sale sale, CancellationToken cancellationToken = default)
    {
        _dbContext.Sales.Add(sale);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
