using Catalogo.Domain.Entities;
using Catalogo.Infrastructure.Data;
using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class TenantIsolationTests
{
    [Test]
    public async Task QueryFilter_DoesNotLeakProductsAcrossTenants()
    {
        var tenantContext = new TenantContext();
        var options = new DbContextOptionsBuilder<CatalogoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        tenantContext.Set("9001234567", "001");
        await using (var seedContext = new CatalogoDbContext(options, tenantContext))
        {
            var own = CreateProduct("Leche", 50001);
            own.AssignTenant("9001234567");
            var other = CreateProduct("Cafe", 50002);
            other.AssignTenant("8007654321");
            seedContext.Products.AddRange(own, other);
            await seedContext.SaveChangesAsync();
        }

        tenantContext.Set("9001234567", "001");
        await using var queryContext = new CatalogoDbContext(options, tenantContext);
        var visible = await queryContext.Products.Select(p => p.Name).ToListAsync();
        var leaked = await queryContext.Products.IgnoreQueryFilters()
            .Where(p => p.TenantId == "8007654321")
            .ToListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(visible, Is.EquivalentTo(new[] { "Leche" }));
            Assert.That(leaked, Has.Count.EqualTo(1));
            Assert.That(visible, Does.Not.Contain("Cafe"));
        });
    }

    private static Product CreateProduct(string name, int internalCode)
    {
        return new Product(
            name,
            "desc",
            10m,
            11001,
            internalCode,
            30m,
            0m,
            25m,
            20m,
            19m);
    }
}
