using Compras.Domain.Entities;
using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;

namespace Compras.Infrastructure.Data;

public sealed class ComprasDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public ComprasDbContext(DbContextOptions<ComprasDbContext> options)
        : this(options, DefaultTenantContext.Instance)
    {
    }

    public ComprasDbContext(DbContextOptions<ComprasDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public string CurrentTenantId => TenantPersistence.ResolveTenantId(_tenantContext);
    public string CurrentSucursalId => TenantPersistence.ResolveSucursalId(_tenantContext);

    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ComprasDbContext).Assembly);
        modelBuilder.Entity<Purchase>().HasQueryFilter(purchase =>
            purchase.TenantId == CurrentTenantId && purchase.SucursalId == CurrentSucursalId);
        modelBuilder.Entity<Supplier>().HasQueryFilter(supplier => supplier.TenantId == CurrentTenantId);
        base.OnModelCreating(modelBuilder);
    }

    public override int SaveChanges()
    {
        StampTenant();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampTenant();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void StampTenant()
    {
        TenantPersistence.StampAddedEntities(
            ChangeTracker.Entries().Where(entry => entry.State == EntityState.Added).Select(entry => entry.Entity),
            _tenantContext);
    }
}
