using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;
using Notificaciones.Domain.Entities;

namespace Notificaciones.Infrastructure.Data;

public class NotificacionesDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public DbSet<Notificacion> Notificaciones { get; set; } = null!;
    public DbSet<InternalNotification> InternalNotifications { get; set; } = null!;
    public DbSet<InternalNotificationRead> InternalNotificationReads { get; set; } = null!;

    public NotificacionesDbContext(DbContextOptions<NotificacionesDbContext> options)
        : this(options, DefaultTenantContext.Instance)
    {
    }

    public NotificacionesDbContext(DbContextOptions<NotificacionesDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public string CurrentTenantId => TenantPersistence.ResolveTenantId(_tenantContext);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Notificacion>(entity =>
        {
            entity.ToTable("Notificaciones");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TenantId).HasMaxLength(20).IsRequired();
            entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            entity.Property(e => e.DocumentoId).IsRequired();
            entity.Property(e => e.NumeroDocumento).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Destinatario).HasMaxLength(256).IsRequired();
            entity.Property(e => e.NombreDestinatario).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Asunto).HasMaxLength(300).IsRequired();
            entity.Property(e => e.Tipo).IsRequired();
            entity.Property(e => e.Canal).IsRequired();
            entity.Property(e => e.Estado).IsRequired();
            entity.Property(e => e.FechaIntento).IsRequired();
            entity.Property(e => e.FechaEnvio).IsRequired(false);
            entity.Property(e => e.ErrorMensaje).HasMaxLength(1000).IsRequired(false);
            entity.Property(e => e.Intentos).IsRequired();

            entity.HasIndex(e => e.DocumentoId);
            entity.HasIndex(e => e.Destinatario);
            entity.HasIndex(e => e.Estado);
            entity.HasIndex(e => e.TenantId);
        });

        modelBuilder.Entity<InternalNotification>(entity =>
        {
            entity.ToTable("InternalNotifications");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TenantId).HasMaxLength(20).IsRequired();
            entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            entity.Property(e => e.Type).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Severity).HasMaxLength(20).IsRequired();
            entity.Property(e => e.TargetRole).HasMaxLength(40).IsRequired();
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Message).HasMaxLength(1000).IsRequired();
            entity.Property(e => e.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(e => e.ProductCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CreatedAtUtc).IsRequired();
            entity.Property(e => e.OccurredAtColombia).IsRequired();
            entity.HasIndex(e => e.TenantId);
            entity.HasIndex(e => new { e.TenantId, e.CreatedAtUtc });
            entity.HasIndex(e => e.SaleId);
        });

        modelBuilder.Entity<InternalNotificationRead>(entity =>
        {
            entity.ToTable("InternalNotificationReads");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TenantId).HasMaxLength(20).IsRequired();
            entity.HasQueryFilter(e => e.TenantId == CurrentTenantId);
            entity.Property(e => e.NotificationId).IsRequired();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.ReadAtUtc).IsRequired();
            entity.HasIndex(e => new { e.TenantId, e.UserId, e.NotificationId }).IsUnique();
        });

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
