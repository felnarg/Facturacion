using Catalogo.Domain.Entities;
using Catalogo.Infrastructure.Data;
using Facturacion.Shared.Tenant;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class ProductZeroPercentPersistenceTests
{
    [Test]
    public async Task Product_WithZeroIvaAndZeroMargins_PersistsExplicitZeros()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var tenantContext = new TenantContext();
        tenantContext.Set("901632266", "001");
        var options = new DbContextOptionsBuilder<CatalogoDbContext>()
            .UseSqlite(connection)
            .Options;

        Guid productId;
        await using (var seedContext = new CatalogoDbContext(options, tenantContext))
        {
            await seedContext.Database.EnsureCreatedAsync();

            var product = new Product(
                "Arroz exento",
                "Canasta familiar",
                2500m,
                22001,
                88001,
                0m,
                0m,
                0m,
                0m,
                0m);
            product.AssignTenant("901632266");
            seedContext.Products.Add(product);
            await seedContext.SaveChangesAsync();
            productId = product.Id;
        }

        await using var queryContext = new CatalogoDbContext(options, tenantContext);
        var stored = await queryContext.Products.SingleAsync(product => product.Id == productId);
        var ivaProperty = queryContext.Model.FindEntityType(typeof(Product))!.FindProperty(nameof(Product.Iva))!;
        var saleProperty = queryContext.Model.FindEntityType(typeof(Product))!.FindProperty(nameof(Product.SalePercentage))!;
        var wholesaleProperty = queryContext.Model.FindEntityType(typeof(Product))!.FindProperty(nameof(Product.WholesaleSalePercentage))!;
        var specialProperty = queryContext.Model.FindEntityType(typeof(Product))!.FindProperty(nameof(Product.SpecialSalePercentage))!;

        Assert.Multiple(() =>
        {
            Assert.That(stored.Iva, Is.EqualTo(0m));
            Assert.That(stored.SalePercentage, Is.EqualTo(0m));
            Assert.That(stored.WholesaleSalePercentage, Is.EqualTo(0m));
            Assert.That(stored.SpecialSalePercentage, Is.EqualTo(0m));
            Assert.That(ivaProperty.FindAnnotation(RelationalAnnotationNames.DefaultValue), Is.Null);
            Assert.That(saleProperty.FindAnnotation(RelationalAnnotationNames.DefaultValue), Is.Null);
            Assert.That(wholesaleProperty.FindAnnotation(RelationalAnnotationNames.DefaultValue), Is.Null);
            Assert.That(specialProperty.FindAnnotation(RelationalAnnotationNames.DefaultValue), Is.Null);
            Assert.That(ivaProperty.ValueGenerated, Is.EqualTo(ValueGenerated.Never));
            Assert.That(saleProperty.ValueGenerated, Is.EqualTo(ValueGenerated.Never));
            Assert.That(wholesaleProperty.ValueGenerated, Is.EqualTo(ValueGenerated.Never));
            Assert.That(specialProperty.ValueGenerated, Is.EqualTo(ValueGenerated.Never));
        });
    }
}
