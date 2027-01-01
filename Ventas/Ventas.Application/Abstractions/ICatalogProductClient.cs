namespace Ventas.Application.Abstractions;

public sealed record CatalogProductSnapshot(
    Guid Id,
    string Name,
    int InternalProductCode,
    decimal Price,
    decimal SalePercentage,
    decimal WholesaleSalePercentage,
    decimal SpecialSalePercentage,
    decimal Iva,
    decimal ConsumptionTaxPercentage,
    decimal IbuaPercentage,
    decimal IcuiPercentage,
    decimal VolumeMl = 0m,
    decimal SugarGramsPer100Ml = 0m,
    string Barcode = "",
    bool IsIncbExempt = false);

public interface ICatalogProductClient
{
    Task<CatalogProductSnapshot?> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default);
}
