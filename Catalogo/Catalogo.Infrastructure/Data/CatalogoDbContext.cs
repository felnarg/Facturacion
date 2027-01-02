using Catalogo.Domain.Entities;
using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;

namespace Catalogo.Infrastructure.Data;

public sealed class CatalogoDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public CatalogoDbContext(DbContextOptions<CatalogoDbContext> options)
        : this(options, DefaultTenantContext.Instance)
    {
    }

    public CatalogoDbContext(DbContextOptions<CatalogoDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public string CurrentTenantId => TenantPersistence.ResolveTenantId(_tenantContext);

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ProductAuditLog> ProductAuditLogs => Set<ProductAuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogoDbContext).Assembly);
        modelBuilder.Entity<Product>().HasQueryFilter(product => product.TenantId == CurrentTenantId);
        modelBuilder.Entity<Category>().HasQueryFilter(category => category.TenantId == CurrentTenantId);
        modelBuilder.Entity<ProductAuditLog>().HasQueryFilter(log => log.TenantId == CurrentTenantId);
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
