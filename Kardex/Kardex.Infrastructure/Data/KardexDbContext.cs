using Facturacion.Shared.Tenant;
using Kardex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kardex.Infrastructure.Data;

public sealed class KardexDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public KardexDbContext(DbContextOptions<KardexDbContext> options)
        : this(options, DefaultTenantContext.Instance)
    {
    }

    public KardexDbContext(DbContextOptions<KardexDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public string CurrentTenantId => TenantPersistence.ResolveTenantId(_tenantContext);
    public string CurrentSucursalId => TenantPersistence.ResolveSucursalId(_tenantContext);

    public DbSet<CreditAccount> CreditAccounts => Set<CreditAccount>();
    public DbSet<CreditMovement> CreditMovements => Set<CreditMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KardexDbContext).Assembly);
        modelBuilder.Entity<CreditAccount>().HasQueryFilter(account =>
            account.TenantId == CurrentTenantId && account.SucursalId == CurrentSucursalId);
        modelBuilder.Entity<CreditMovement>().HasQueryFilter(movement =>
            movement.TenantId == CurrentTenantId && movement.SucursalId == CurrentSucursalId);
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
