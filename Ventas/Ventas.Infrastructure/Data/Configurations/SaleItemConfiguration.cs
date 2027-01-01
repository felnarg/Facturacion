using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ventas.Domain.Entities;

namespace Ventas.Infrastructure.Data.Configurations;

public sealed class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
{
    public void Configure(EntityTypeBuilder<SaleItem> builder)
    {
        builder.ToTable("SaleItems");

        builder.HasKey(item => item.Id);

        builder.Property(item => item.TenantId)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(item => item.SucursalId)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(item => item.ProductId)
            .IsRequired();

        builder.Property(item => item.ProductCode)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(item => item.ProductName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(item => item.Quantity)
            .IsRequired();

        builder.Property(item => item.UnitPrice).HasColumnType("decimal(18,2)");
        builder.Property(item => item.Discount).HasColumnType("decimal(18,2)");
        builder.Property(item => item.Subtotal).HasColumnType("decimal(18,2)");
        builder.Property(item => item.IvaRate).HasColumnType("decimal(5,2)");
        builder.Property(item => item.IvaAmount).HasColumnType("decimal(18,2)");
        builder.Property(item => item.IncRate).HasColumnType("decimal(5,2)");
        builder.Property(item => item.IncAmount).HasColumnType("decimal(18,2)");
        builder.Property(item => item.IbuaRate).HasColumnType("decimal(18,2)");
        builder.Property(item => item.IbuaAmount).HasColumnType("decimal(18,2)");
        builder.Property(item => item.IcuiRate).HasColumnType("decimal(5,2)");
        builder.Property(item => item.IcuiAmount).HasColumnType("decimal(18,2)");
        builder.Property(item => item.VolumeMl).HasColumnType("decimal(18,2)").HasDefaultValue(0m);
        builder.Property(item => item.SugarGramsPer100Ml).HasColumnType("decimal(18,2)").HasDefaultValue(0m);
        builder.Property(item => item.TotalTaxes).HasColumnType("decimal(18,2)");
        builder.Property(item => item.LineTotal).HasColumnType("decimal(18,2)");
        builder.Property(item => item.IsPackagingBag).HasDefaultValue(false).IsRequired();
    }
}
