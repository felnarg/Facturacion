using System.Globalization;
using Catalogo.Application.DTOs;
using Catalogo.Domain.Entities;

namespace Catalogo.Application.Services;

public static class ProductChangeTracker
{
    public static IReadOnlyList<ProductFieldChangeDto> SnapshotCreated(Product product)
    {
        return Capture(null, product, isActive: true);
    }

    public static IReadOnlyList<ProductFieldChangeDto> Diff(Product before, Product after)
    {
        return Capture(before, after, isActive: true)
            .Where(change => !string.Equals(change.OldValue, change.NewValue, StringComparison.Ordinal))
            .ToList();
    }

    public static IReadOnlyList<ProductFieldChangeDto> SnapshotDeactivated(Product product)
    {
        return
        [
            new ProductFieldChangeDto("IsActive", "true", "false")
        ];
    }

    private static IReadOnlyList<ProductFieldChangeDto> Capture(Product? before, Product after, bool isActive)
    {
        return
        [
            Change("Name", before?.Name, after.Name),
            Change("Description", before?.Description, after.Description),
            Change("InternalProductCode", Format(before?.InternalProductCode), Format(after.InternalProductCode)),
            Change("SupplierProductCode", Format(before?.SupplierProductCode), Format(after.SupplierProductCode)),
            Change("Barcode", before?.Barcode, after.Barcode),
            Change("RetailPrice", Format(before?.SalePercentage), Format(after.SalePercentage)),
            Change("WholesalePrice", Format(before?.WholesaleSalePercentage), Format(after.WholesaleSalePercentage)),
            Change("SpecialPrice", Format(before?.SpecialSalePercentage), Format(after.SpecialSalePercentage)),
            Change("CostPrice", Format(before?.Price), Format(after.Price)),
            Change("VatRate", Format(before?.Iva), Format(after.Iva)),
            Change("ConsumptionTaxPercentage", Format(before?.ConsumptionTaxPercentage), Format(after.ConsumptionTaxPercentage)),
            Change("IbuaPercentage", Format(before?.IbuaPercentage), Format(after.IbuaPercentage)),
            Change("IcuiPercentage", Format(before?.IcuiPercentage), Format(after.IcuiPercentage)),
            Change("VolumeMl", Format(before?.VolumeMl), Format(after.VolumeMl)),
            Change("SugarGramsPer100Ml", Format(before?.SugarGramsPer100Ml), Format(after.SugarGramsPer100Ml)),
            Change("IsIncbExempt", Format(before?.IsIncbExempt), Format(after.IsIncbExempt)),
            Change("CategoryId", Format(before?.CategoryId), Format(after.CategoryId)),
            Change("IsActive", before is null ? string.Empty : "true", isActive ? "true" : "false")
        ];
    }

    private static ProductFieldChangeDto Change(string field, string? oldValue, string? newValue)
    {
        return new ProductFieldChangeDto(field, oldValue ?? string.Empty, newValue ?? string.Empty);
    }

    private static string Format(decimal? value) =>
        value is { } number ? number.ToString("0.############################", CultureInfo.InvariantCulture) : string.Empty;

    private static string Format(int? value) =>
        value is { } number ? number.ToString(CultureInfo.InvariantCulture) : string.Empty;

    private static string Format(bool? value) =>
        value is { } flag ? (flag ? "true" : "false") : string.Empty;

    private static string Format(Guid? value) =>
        value is { } id && id != Guid.Empty ? id.ToString() : string.Empty;
}
