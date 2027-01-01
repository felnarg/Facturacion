using Catalogo.Domain.Entities;
using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalogo.Infrastructure.Data.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasKey(product => product.Id);

        builder.Property(product => product.TenantId)
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(product => new { product.TenantId, product.InternalProductCode })
            .IsUnique();

        builder.Property(product => product.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(product => product.Description)
            .HasMaxLength(1000);

        builder.Property(product => product.SupplierProductCode)
            .IsRequired();

        builder.Property(product => product.InternalProductCode)
            .IsRequired();

        builder.Property(product => product.SalePercentage)
            .HasColumnType("decimal(5,2)")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(product => product.ConsumptionTaxPercentage)
            .HasColumnType("decimal(5,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(product => product.WholesaleSalePercentage)
            .HasColumnType("decimal(5,2)")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(product => product.SpecialSalePercentage)
            .HasColumnType("decimal(5,2)")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(product => product.Iva)
            .HasColumnType("decimal(5,2)")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(product => product.IbuaPercentage)
            .HasColumnType("decimal(5,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(product => product.IcuiPercentage)
            .HasColumnType("decimal(5,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(product => product.VolumeMl)
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(product => product.SugarGramsPer100Ml)
            .HasColumnType("decimal(18,2)")
            .HasDefaultValue(0m)
            .IsRequired();

        builder.Property(product => product.CategoryId);

        builder.Property(product => product.Barcode)
            .HasMaxLength(40)
            .HasDefaultValue(string.Empty)
            .IsRequired();

        builder.Property(product => product.IsIncbExempt)
            .HasDefaultValue(false)
            .IsRequired();

        builder.HasIndex(product => new { product.TenantId, product.Barcode })
            .IsUnique()
            .HasFilter("[Barcode] <> ''");

        builder.Property(product => product.Price)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(product => product.CreatedAt)
            .IsRequired();

        builder.Property(product => product.UpdatedAt)
            .IsRequired();

        var seedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        builder.HasData(
            new
            {
                Id = Guid.Parse("2b6d7b3f-7c3c-4f6d-a9f5-7c5b5b9e0f01"),
                TenantId = TenantDefaults.DefaultTenantId,
                Name = "Producto base",
                Description = "Producto de ejemplo para el catalogo",
                Price = 19.99m,
                SupplierProductCode = 11001,
                InternalProductCode = 50001,
                SalePercentage = 30m,
                ConsumptionTaxPercentage = 0m,
                WholesaleSalePercentage = 25m,
                SpecialSalePercentage = 20m,
                Iva = 19m,
                IbuaPercentage = 0m,
                IcuiPercentage = 0m,
                VolumeMl = 0m,
                SugarGramsPer100Ml = 0m,
                Barcode = string.Empty,
                IsIncbExempt = false,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new
            {
                Id = Guid.Parse("9a2e8f9a-6d6d-4b6a-9c5f-1f8b6f3e4e02"),
                TenantId = TenantDefaults.DefaultTenantId,
                Name = "Producto premium",
                Description = "Producto premium de ejemplo",
                Price = 79.99m,
                SupplierProductCode = 11002,
                InternalProductCode = 50002,
                SalePercentage = 25m,
                ConsumptionTaxPercentage = 0m,
                WholesaleSalePercentage = 25m,
                SpecialSalePercentage = 20m,
                Iva = 19m,
                IbuaPercentage = 0m,
                IcuiPercentage = 0m,
                VolumeMl = 0m,
                SugarGramsPer100Ml = 0m,
                Barcode = string.Empty,
                IsIncbExempt = false,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            });
    }
}
