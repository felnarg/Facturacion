namespace Facturacion.Shared.Catalog;

public static class PlasticBagCatalog
{
    public const string SmallBarcode = "BOLSA-PEQ";
    public const string LargeBarcode = "BOLSA-GRA";
    public const string SmallName = "Bolsa plástica pequeña";
    public const string LargeName = "Bolsa plástica grande";
    public const int SmallInternalCode = 90001;
    public const int LargeInternalCode = 90002;
    public const int SmallSupplierCode = 19001;
    public const int LargeSupplierCode = 19002;
    public const decimal SmallPrice = 80m;
    public const decimal LargePrice = 120m;

    public static readonly Guid SmallProductId = Guid.Parse("7c0a1b2c-3d4e-4f50-8a61-b015a0000001");
    public static readonly Guid LargeProductId = Guid.Parse("7c0a1b2c-3d4e-4f50-8a61-b015a0000002");

    public static Guid SmallProductIdForTenant(string tenantId) =>
        ProductIdForTenant(tenantId, SmallBarcode, SmallProductId);

    public static Guid LargeProductIdForTenant(string tenantId) =>
        ProductIdForTenant(tenantId, LargeBarcode, LargeProductId);

    private static Guid ProductIdForTenant(string tenantId, string barcode, Guid defaultTenantId)
    {
        if (string.Equals(tenantId, "901632266", StringComparison.Ordinal))
        {
            return defaultTenantId;
        }

        var bytes = System.Security.Cryptography.MD5.HashData(
            System.Text.Encoding.UTF8.GetBytes($"{tenantId}:{barcode}"));
        return new Guid(bytes);
    }

    public static bool IsPlasticBag(string? barcode, string? name = null, int internalProductCode = 0)
    {
        if (IsPlasticBagCode(barcode))
        {
            return true;
        }

        if (internalProductCode is SmallInternalCode or LargeInternalCode)
        {
            return true;
        }

        return string.Equals(name, SmallName, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(name, LargeName, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsPlasticBagCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        var normalized = code.Trim();
        return string.Equals(normalized, SmallBarcode, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(normalized, LargeBarcode, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(normalized, SmallInternalCode.ToString(), StringComparison.Ordinal) ||
               string.Equals(normalized, LargeInternalCode.ToString(), StringComparison.Ordinal);
    }
}
