using Facturacion.Shared.Tenant;

namespace Inventario.Domain.Entities;

public static class StockMovementTypes
{
    public const string PurchaseIn = "PurchaseIn";
    public const string SaleOut = "SaleOut";
    public const string Adjustment = "Adjustment";
}

public class StockMovement : ISucursalEntity
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string SucursalId { get; private set; } = string.Empty;
    public Guid ProductId { get; private set; }
    public string MovementType { get; private set; } = StockMovementTypes.Adjustment;
    public string ReferenceType { get; private set; } = string.Empty;
    public Guid? ReferenceId { get; private set; }
    public int QuantityDelta { get; private set; }
    public decimal UnitCost { get; private set; }
    public int BalanceAfter { get; private set; }
    public string Notes { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    private StockMovement()
    {
    }

    public StockMovement(
        Guid productId,
        string movementType,
        string referenceType,
        Guid? referenceId,
        int quantityDelta,
        decimal unitCost,
        int balanceAfter,
        string? notes)
    {
        if (productId == Guid.Empty)
        {
            throw new ArgumentException("El producto es obligatorio.", nameof(productId));
        }

        if (movementType is not (StockMovementTypes.PurchaseIn or StockMovementTypes.SaleOut or StockMovementTypes.Adjustment))
        {
            throw new ArgumentException("El tipo de movimiento no es válido.", nameof(movementType));
        }

        Id = Guid.NewGuid();
        ProductId = productId;
        MovementType = movementType;
        ReferenceType = string.IsNullOrWhiteSpace(referenceType) ? movementType : referenceType.Trim();
        ReferenceId = referenceId;
        QuantityDelta = quantityDelta;
        UnitCost = unitCost < 0 ? 0 : unitCost;
        BalanceAfter = balanceAfter;
        Notes = notes?.Trim() ?? string.Empty;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void AssignTenant(string tenantId)
    {
        TenantId = tenantId;
    }

    public void AssignSucursal(string sucursalId)
    {
        SucursalId = sucursalId;
    }
}
