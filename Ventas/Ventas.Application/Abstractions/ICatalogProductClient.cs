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
    decimal IcuiPercentage);

public interface ICatalogProductClient
{
    Task<CatalogProductSnapshot?> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default);
}
