using Catalogo.Domain.Entities;
using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalogo.Infrastructure.Data.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public static readonly Guid DefaultCategoryId = Guid.Parse("11111111-1111-4111-8111-111111111111");

    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");
        builder.HasKey(category => category.Id);
        builder.Property(category => category.TenantId).HasMaxLength(20).IsRequired();
        builder.Property(category => category.Name).HasMaxLength(120).IsRequired();
        builder.Property(category => category.CreatedAt).IsRequired();
        builder.HasIndex(category => new { category.TenantId, category.Name }).IsUnique();

        builder.HasData(new
        {
            Id = DefaultCategoryId,
            TenantId = TenantDefaults.DefaultTenantId,
            Name = "General",
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}
