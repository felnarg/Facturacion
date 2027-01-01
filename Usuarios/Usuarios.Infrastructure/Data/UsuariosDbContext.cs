using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;
using Usuarios.Domain.Entities;

namespace Usuarios.Infrastructure.Data;

public sealed class UsuariosDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public UsuariosDbContext(DbContextOptions<UsuariosDbContext> options)
        : this(options, DefaultTenantContext.Instance)
    {
    }

    public UsuariosDbContext(DbContextOptions<UsuariosDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public string CurrentTenantId => TenantPersistence.ResolveTenantId(_tenantContext);

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(UsuariosDbContext).Assembly);
        modelBuilder.Entity<User>().HasQueryFilter(user => user.TenantId == CurrentTenantId);
        modelBuilder.Entity<SupportTicket>().HasQueryFilter(ticket => ticket.TenantId == CurrentTenantId);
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
