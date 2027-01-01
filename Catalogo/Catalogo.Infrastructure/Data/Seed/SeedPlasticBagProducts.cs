using Catalogo.Domain.Entities;
using Facturacion.Shared.Catalog;
using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;

namespace Catalogo.Infrastructure.Data.Seed;

public static class SeedPlasticBagProducts
{
    public static async Task SeedAsync(CatalogoDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var tenantIds = await dbContext.Products.IgnoreQueryFilters()
            .Select(product => product.TenantId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (!tenantIds.Contains(TenantDefaults.DefaultTenantId, StringComparer.Ordinal))
        {
            tenantIds.Add(TenantDefaults.DefaultTenantId);
        }

        foreach (var tenantId in tenantIds.Where(id => id is { Length: > 0 }))
        {
            await EnsureBagAsync(
                dbContext,
                tenantId,
                PlasticBagCatalog.SmallProductIdForTenant(tenantId),
                PlasticBagCatalog.SmallName,
                PlasticBagCatalog.SmallBarcode,
                PlasticBagCatalog.SmallPrice,
                PlasticBagCatalog.SmallSupplierCode,
                PlasticBagCatalog.SmallInternalCode,
                cancellationToken);

            await EnsureBagAsync(
                dbContext,
                tenantId,
                PlasticBagCatalog.LargeProductIdForTenant(tenantId),
                PlasticBagCatalog.LargeName,
                PlasticBagCatalog.LargeBarcode,
                PlasticBagCatalog.LargePrice,
                PlasticBagCatalog.LargeSupplierCode,
                PlasticBagCatalog.LargeInternalCode,
                cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureBagAsync(
        CatalogoDbContext dbContext,
        string tenantId,
        Guid productId,
        string name,
        string barcode,
        decimal price,
        int supplierCode,
        int internalCode,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.Products.IgnoreQueryFilters()
            .AnyAsync(
                product => product.TenantId == tenantId &&
                           (product.Barcode == barcode || product.InternalProductCode == internalCode),
                cancellationToken);
        if (exists)
        {
            return;
        }

        var product = new Product(
            name,
            "Bolsa plástica de catálogo. El INCB solo aplica si se entrega para empacar la compra.",
            price,
            supplierCode,
            internalCode,
            0m,
            0m,
            0m,
            0m,
            19m,
            barcode: barcode,
            id: productId,
            isIncbExempt: false);
        product.AssignTenant(tenantId);
        dbContext.Products.Add(product);
    }
}
