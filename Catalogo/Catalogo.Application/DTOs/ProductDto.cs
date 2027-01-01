namespace Catalogo.Application.DTOs;

public sealed record ProductDto(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    int SupplierProductCode,
    int InternalProductCode,
    decimal SalePercentage,
    decimal ConsumptionTaxPercentage,
    decimal WholesaleSalePercentage,
    decimal SpecialSalePercentage,
    decimal Iva,
    decimal IbuaPercentage,
    decimal IcuiPercentage,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    decimal VolumeMl = 0m,
    decimal SugarGramsPer100Ml = 0m,
    Guid? CategoryId = null,
    string Barcode = "",
    bool IsIncbExempt = false);
