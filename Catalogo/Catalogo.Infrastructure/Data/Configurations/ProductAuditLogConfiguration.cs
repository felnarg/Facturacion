using Catalogo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalogo.Infrastructure.Data.Configurations;

public sealed class ProductAuditLogConfiguration : IEntityTypeConfiguration<ProductAuditLog>
{
    public void Configure(EntityTypeBuilder<ProductAuditLog> builder)
    {
        builder.ToTable("ProductAuditLogs");
        builder.HasKey(log => log.Id);

        builder.Property(log => log.TenantId)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(log => log.ProductId)
            .IsRequired();

        builder.Property(log => log.Action)
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(log => log.ChangedBy)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(log => log.ChangedAtUtc)
            .IsRequired();

        builder.Property(log => log.ChangesJson)
            .IsRequired();

        builder.HasIndex(log => new { log.TenantId, log.ProductId, log.ChangedAtUtc });
    }
}
