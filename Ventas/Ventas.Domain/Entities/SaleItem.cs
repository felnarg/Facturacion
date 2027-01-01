using Facturacion.Shared.Tenant;

namespace Ventas.Domain.Entities;

public class SaleItem : ISucursalEntity
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string SucursalId { get; private set; } = string.Empty;
    public Guid SaleId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductCode { get; private set; } = string.Empty;
    public string ProductName { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Discount { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal IvaRate { get; private set; }
    public decimal IvaAmount { get; private set; }
    public decimal IncRate { get; private set; }
    public decimal IncAmount { get; private set; }
    public decimal IbuaRate { get; private set; }
    public decimal IbuaAmount { get; private set; }
    public decimal IcuiRate { get; private set; }
    public decimal IcuiAmount { get; private set; }
    public decimal VolumeMl { get; private set; }
    public decimal SugarGramsPer100Ml { get; private set; }
    public decimal TotalTaxes { get; private set; }
    public decimal LineTotal { get; private set; }
    public bool IsPackagingBag { get; private set; }

    private SaleItem()
    {
    }

    public SaleItem(
        Guid productId,
        string productCode,
        string productName,
        int quantity,
        decimal unitPrice,
        decimal discount,
        decimal subtotal,
        decimal ivaRate,
        decimal ivaAmount,
        decimal incRate,
        decimal incAmount,
        decimal ibuaRate,
        decimal ibuaAmount,
        decimal icuiRate,
        decimal icuiAmount,
        decimal totalTaxes,
        decimal lineTotal,
        decimal volumeMl = 0m,
        decimal sugarGramsPer100Ml = 0m,
        bool isPackagingBag = false)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "La cantidad debe ser mayor a cero.");
        }

        Id = Guid.NewGuid();
        ProductId = productId;
        ProductCode = productCode;
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Discount = discount;
        Subtotal = subtotal;
        IvaRate = ivaRate;
        IvaAmount = ivaAmount;
        IncRate = incRate;
        IncAmount = incAmount;
        IbuaRate = ibuaRate;
        IbuaAmount = ibuaAmount;
        IcuiRate = icuiRate;
        IcuiAmount = icuiAmount;
        VolumeMl = volumeMl;
        SugarGramsPer100Ml = sugarGramsPer100Ml;
        TotalTaxes = totalTaxes;
        LineTotal = lineTotal;
        IsPackagingBag = isPackagingBag;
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
