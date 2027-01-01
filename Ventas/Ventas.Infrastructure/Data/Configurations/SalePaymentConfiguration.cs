using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ventas.Domain.Entities;

namespace Ventas.Infrastructure.Data.Configurations;

public sealed class SalePaymentConfiguration : IEntityTypeConfiguration<SalePayment>
{
    public void Configure(EntityTypeBuilder<SalePayment> builder)
    {
        builder.ToTable("SalePayments");

        builder.HasKey(payment => payment.Id);

        builder.Property(payment => payment.TenantId)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(payment => payment.SucursalId)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(payment => payment.Method)
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(payment => payment.PaymentMeansCode)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(payment => payment.Amount).HasColumnType("decimal(18,2)");
        builder.Property(payment => payment.SortOrder).IsRequired();
    }
}
