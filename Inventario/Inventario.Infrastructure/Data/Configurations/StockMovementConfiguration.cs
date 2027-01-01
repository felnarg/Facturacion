using Inventario.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventario.Infrastructure.Data.Configurations;

public sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovements");

        builder.HasKey(stockMovement => stockMovement.Id);

        builder.Property(stockMovement => stockMovement.TenantId)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(stockMovement => stockMovement.SucursalId)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(stockMovement => stockMovement.MovementType)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(stockMovement => stockMovement.ReferenceType)
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(stockMovement => stockMovement.UnitCost)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(stockMovement => stockMovement.Notes)
            .HasMaxLength(400)
            .IsRequired();

        builder.Property(stockMovement => stockMovement.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(stockMovement => stockMovement.ProductId);
        builder.HasIndex(stockMovement => stockMovement.ReferenceId);
        builder.HasIndex(stockMovement => new { stockMovement.TenantId, stockMovement.SucursalId, stockMovement.CreatedAtUtc });

        builder.HasData(Inventario.Infrastructure.Data.Seed.SeedStocks.GetMovements());
    }
}
