using Facturacion.Shared.Catalog;
using Facturacion.Shared.Tenant;
using Inventario.Domain.Entities;

namespace Inventario.Infrastructure.Data.Seed;

public static class SeedStocks
{
    private static readonly Guid Product1Id = Guid.Parse("2b6d7b3f-7c3c-4f6d-a9f5-7c5b5b9e0f01");
    private static readonly Guid Product2Id = Guid.Parse("9a2e8f9a-6d6d-4b6a-9c5f-1f8b6f3e4e02");
    private static readonly Guid SmallBagId = PlasticBagCatalog.SmallProductId;
    private static readonly Guid LargeBagId = PlasticBagCatalog.LargeProductId;

    public static IEnumerable<object> GetStocks()
    {
        var createdAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        return new List<object>
        {
            new
            {
                Id = Guid.Parse("d34e9a8b-1111-4444-8888-c75b5b9e0f01"),
                TenantId = TenantDefaults.DefaultTenantId,
                SucursalId = "001",
                ProductId = Product1Id,
                Quantity = 100,
                CreatedAt = createdAt,
                UpdatedAt = createdAt
            },
            new
            {
                Id = Guid.Parse("e56f8b9c-2222-4444-8888-1f8b6f3e4e02"),
                TenantId = TenantDefaults.DefaultTenantId,
                SucursalId = "001",
                ProductId = Product2Id,
                Quantity = 50,
                CreatedAt = createdAt,
                UpdatedAt = createdAt
            },
            new
            {
                Id = Guid.Parse("b015a000-0001-4444-8888-c75b5b9e0f01"),
                TenantId = TenantDefaults.DefaultTenantId,
                SucursalId = "001",
                ProductId = SmallBagId,
                Quantity = 1000,
                CreatedAt = createdAt,
                UpdatedAt = createdAt
            },
            new
            {
                Id = Guid.Parse("b015a000-0002-4444-8888-c75b5b9e0f02"),
                TenantId = TenantDefaults.DefaultTenantId,
                SucursalId = "001",
                ProductId = LargeBagId,
                Quantity = 1000,
                CreatedAt = createdAt,
                UpdatedAt = createdAt
            }
        };
    }

    public static IEnumerable<object> GetMovements()
    {
        var createdAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        return new List<object>
        {
            new
            {
                Id = Guid.Parse("f67a8b9c-3333-4444-8888-c75b5b9e0f01"),
                TenantId = TenantDefaults.DefaultTenantId,
                SucursalId = "001",
                ProductId = Product1Id,
                MovementType = StockMovementTypes.PurchaseIn,
                ReferenceType = "Seed",
                ReferenceId = (Guid?)null,
                QuantityDelta = 100,
                UnitCost = 0m,
                BalanceAfter = 100,
                Notes = "Saldo inicial de inventario",
                CreatedAtUtc = createdAt
            },
            new
            {
                Id = Guid.Parse("a89b7c6d-4444-4444-8888-1f8b6f3e4e02"),
                TenantId = TenantDefaults.DefaultTenantId,
                SucursalId = "001",
                ProductId = Product2Id,
                MovementType = StockMovementTypes.PurchaseIn,
                ReferenceType = "Seed",
                ReferenceId = (Guid?)null,
                QuantityDelta = 50,
                UnitCost = 0m,
                BalanceAfter = 50,
                Notes = "Saldo inicial de inventario",
                CreatedAtUtc = createdAt
            },
            new
            {
                Id = Guid.Parse("b015a000-0003-4444-8888-c75b5b9e0f03"),
                TenantId = TenantDefaults.DefaultTenantId,
                SucursalId = "001",
                ProductId = SmallBagId,
                MovementType = StockMovementTypes.PurchaseIn,
                ReferenceType = "Seed",
                ReferenceId = (Guid?)null,
                QuantityDelta = 1000,
                UnitCost = 0m,
                BalanceAfter = 1000,
                Notes = "Saldo inicial de bolsas plásticas pequeñas",
                CreatedAtUtc = createdAt
            },
            new
            {
                Id = Guid.Parse("b015a000-0004-4444-8888-c75b5b9e0f04"),
                TenantId = TenantDefaults.DefaultTenantId,
                SucursalId = "001",
                ProductId = LargeBagId,
                MovementType = StockMovementTypes.PurchaseIn,
                ReferenceType = "Seed",
                ReferenceId = (Guid?)null,
                QuantityDelta = 1000,
                UnitCost = 0m,
                BalanceAfter = 1000,
                Notes = "Saldo inicial de bolsas plásticas grandes",
                CreatedAtUtc = createdAt
            }
        };
    }
}
