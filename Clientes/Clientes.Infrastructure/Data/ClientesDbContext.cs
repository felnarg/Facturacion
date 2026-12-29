using Clientes.Domain.Entities;
using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;

namespace Clientes.Infrastructure.Data;

public sealed class ClientesDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public ClientesDbContext(DbContextOptions<ClientesDbContext> options)
        : this(options, DefaultTenantContext.Instance)
    {
    }

    public ClientesDbContext(DbContextOptions<ClientesDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public string CurrentTenantId => TenantPersistence.ResolveTenantId(_tenantContext);

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<SaleHistory> SaleHistories => Set<SaleHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClientesDbContext).Assembly);
        modelBuilder.Entity<Customer>().HasQueryFilter(customer => customer.TenantId == CurrentTenantId);
        modelBuilder.Entity<SaleHistory>().HasQueryFilter(history => history.TenantId == CurrentTenantId);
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
