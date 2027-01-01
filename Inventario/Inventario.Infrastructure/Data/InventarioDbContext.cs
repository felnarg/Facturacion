using Facturacion.Shared.Tenant;
using Inventario.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Infrastructure.Data;

public sealed class InventarioDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public InventarioDbContext(DbContextOptions<InventarioDbContext> options)
        : this(options, DefaultTenantContext.Instance)
    {
    }

    public InventarioDbContext(DbContextOptions<InventarioDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public string CurrentTenantId => TenantPersistence.ResolveTenantId(_tenantContext);
    public string CurrentSucursalId => TenantPersistence.ResolveSucursalId(_tenantContext);

    public DbSet<Stock> Stocks => Set<Stock>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventarioDbContext).Assembly);
        modelBuilder.Entity<Stock>().HasQueryFilter(stock =>
            stock.TenantId == CurrentTenantId && stock.SucursalId == CurrentSucursalId);
        modelBuilder.Entity<StockMovement>().HasQueryFilter(movement =>
            movement.TenantId == CurrentTenantId && movement.SucursalId == CurrentSucursalId);
        base.OnModelCreating(modelBuilder);
    }

    public override int SaveChanges()
    {
        StampTenant();
        EnsureStockMovementsAreImmutable();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampTenant();
        EnsureStockMovementsAreImmutable();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void EnsureStockMovementsAreImmutable()
    {
        var mutated = ChangeTracker.Entries<StockMovement>()
            .Any(entry => entry.State is EntityState.Modified or EntityState.Deleted);
        if (mutated)
        {
            throw new InvalidOperationException("Los movimientos de inventario (Kardex) son inmutables.");
        }
    }

    private void StampTenant()
    {
        TenantPersistence.StampAddedEntities(
            ChangeTracker.Entries().Where(entry => entry.State == EntityState.Added).Select(entry => entry.Entity),
            _tenantContext);
    }
}
