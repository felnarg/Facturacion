using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;
using Ventas.Domain.Entities;

namespace Ventas.Infrastructure.Data;

public sealed class VentasDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public VentasDbContext(DbContextOptions<VentasDbContext> options)
        : this(options, DefaultTenantContext.Instance)
    {
    }

    public VentasDbContext(DbContextOptions<VentasDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public string CurrentTenantId => TenantPersistence.ResolveTenantId(_tenantContext);
    public string CurrentSucursalId => TenantPersistence.ResolveSucursalId(_tenantContext);

    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<SalePayment> SalePayments => Set<SalePayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VentasDbContext).Assembly);
        modelBuilder.Entity<Sale>().HasQueryFilter(sale =>
            sale.TenantId == CurrentTenantId && sale.SucursalId == CurrentSucursalId);
        modelBuilder.Entity<SaleItem>().HasQueryFilter(item =>
            item.TenantId == CurrentTenantId && item.SucursalId == CurrentSucursalId);
        modelBuilder.Entity<SalePayment>().HasQueryFilter(payment =>
            payment.TenantId == CurrentTenantId && payment.SucursalId == CurrentSucursalId);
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
