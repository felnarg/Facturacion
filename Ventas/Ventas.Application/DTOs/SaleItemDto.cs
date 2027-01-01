namespace Ventas.Application.DTOs;

public sealed record SaleItemDto(
    Guid ProductId,
    int Quantity,
    string ProductCode,
    string ProductName,
    decimal UnitPrice,
    decimal Discount,
    decimal Subtotal,
    decimal IvaRate,
    decimal IvaAmount,
    decimal IncRate,
    decimal IncAmount,
    decimal IbuaRate,
    decimal IbuaAmount,
    decimal IcuiRate,
    decimal IcuiAmount,
    decimal TotalTaxes,
    decimal LineTotal,
    IReadOnlyList<SaleItemTaxDto> Taxes,
    decimal VolumeMl = 0m,
    decimal SugarGramsPer100Ml = 0m,
    bool IsPackagingBag = false);
