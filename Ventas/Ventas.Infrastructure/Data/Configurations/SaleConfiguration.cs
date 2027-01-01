using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ventas.Domain.Entities;

namespace Ventas.Infrastructure.Data.Configurations;

public sealed class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.ToTable("Sales");

        builder.HasKey(sale => sale.Id);

        builder.Property(sale => sale.TenantId)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(sale => sale.SucursalId)
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(sale => new { sale.TenantId, sale.SucursalId });

        builder.Property(sale => sale.CreatedAt)
            .IsRequired();

        builder.Property(sale => sale.SoldAt)
            .IsRequired();

        builder.Property(sale => sale.CustomerIdentificationType)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(sale => sale.CustomerIdentification)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(sale => sale.CustomerName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(sale => sale.CustomerEmail)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(sale => sale.RequestedDocumentType)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(sale => sale.PaymentForm)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(sale => sale.PaymentMeans)
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(sale => sale.PaymentMeansCode)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(sale => sale.SaleType)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(sale => sale.PlasticBagRate).HasColumnType("decimal(18,2)");
        builder.Property(sale => sale.PlasticBagTaxAmount).HasColumnType("decimal(18,2)");
        builder.Property(sale => sale.Subtotal).HasColumnType("decimal(18,2)");
        builder.Property(sale => sale.TotalDiscount).HasColumnType("decimal(18,2)");
        builder.Property(sale => sale.TotalTaxes).HasColumnType("decimal(18,2)");
        builder.Property(sale => sale.GrandTotal).HasColumnType("decimal(18,2)");

        builder.HasMany(sale => sale.Items)
            .WithOne()
            .HasForeignKey(item => item.SaleId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(sale => sale.Payments)
            .WithOne()
            .HasForeignKey(payment => payment.SaleId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
