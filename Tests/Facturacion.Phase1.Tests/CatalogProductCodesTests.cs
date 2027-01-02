using Catalogo.Application.DTOs;
using Catalogo.Application.Services;
using Catalogo.Application.Validation;
using Catalogo.Domain.Entities;
using Catalogo.Infrastructure.Data;
using Catalogo.Infrastructure.Repositories;
using Facturacion.Shared.Tenant;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class CatalogProductCodesTests
{
    [Test]
    public async Task CreateAsync_AllowsDuplicateInternalCodeAndFindsBothByCode()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var tenantContext = new TenantContext();
        tenantContext.Set("901632266", "001");
        var options = new DbContextOptionsBuilder<CatalogoDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new CatalogoDbContext(options, tenantContext);
        await context.Database.EnsureCreatedAsync();
        var service = CreateService(context);

        var first = await service.CreateAsync(BuildRequest("Gaseosa 350", 70001, "770111"));
        var second = await service.CreateAsync(BuildRequest("Gaseosa 400", 70001, "770222"));
        var byInternal = await service.FindByCodeAsync("70001");
        var byBarcode = await service.FindByCodeAsync("770111");
        var search = await service.SearchAsync("770222");

        Assert.Multiple(() =>
        {
            Assert.That(first.InternalProductCode, Is.EqualTo(70001));
            Assert.That(second.InternalProductCode, Is.EqualTo(70001));
            Assert.That(first.Barcode, Is.EqualTo("770111"));
            Assert.That(second.Barcode, Is.EqualTo("770222"));
            Assert.That(byInternal, Has.Count.EqualTo(2));
            Assert.That(byInternal.Select(product => product.Name), Does.Contain("Gaseosa 350"));
            Assert.That(byInternal.Select(product => product.Name), Does.Contain("Gaseosa 400"));
            Assert.That(byBarcode, Has.Count.EqualTo(1));
            Assert.That(byBarcode[0].Id, Is.EqualTo(first.Id));
            Assert.That(search, Has.Count.EqualTo(1));
            Assert.That(search[0].Barcode, Is.EqualTo("770222"));
        });
    }

    [Test]
    public async Task FindByCodeAsync_IsTenantScopedAndCaseInsensitiveForBarcode()
    {
        var options = new DbContextOptionsBuilder<CatalogoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var tenantA = new TenantContext();
        tenantA.Set("901632266", "001");
        await using var dbA = new CatalogoDbContext(options, tenantA);
        var product = new Product(
            "Arroz",
            "Grano",
            2500m,
            11,
            88001,
            10m,
            0m,
            8m,
            5m,
            19m,
            barcode: "abc-99");
        product.AssignTenant("901632266");
        dbA.Products.Add(product);
        await dbA.SaveChangesAsync();

        var serviceA = CreateService(dbA);
        var found = await serviceA.FindByCodeAsync("ABC-99");

        var tenantB = new TenantContext();
        tenantB.Set("8007654321", "001");
        await using var dbB = new CatalogoDbContext(options, tenantB);
        var leaked = await CreateService(dbB).FindByCodeAsync("ABC-99");

        Assert.Multiple(() =>
        {
            Assert.That(found, Has.Count.EqualTo(1));
            Assert.That(found[0], Is.Not.Null);
            Assert.That(found[0].Barcode, Is.EqualTo("ABC-99"));
            Assert.That(leaked, Is.Empty);
        });
    }

    private static ProductService CreateService(CatalogoDbContext context)
    {
        return new ProductService(
            new ProductRepository(context),
            new CategoryRepository(context),
            new NoOpEventBus(),
            new CreateProductRequestValidator(),
            new UpdateProductRequestValidator(),
            new ProductAuditLogRepository(context),
            new SystemCurrentUserAccessor());
    }

    private static CreateProductRequest BuildRequest(string name, int internalCode, string barcode)
    {
        return new CreateProductRequest
        {
            Name = name,
            Description = name,
            Price = 1500,
            SupplierProductCode = internalCode + 10,
            InternalProductCode = internalCode,
            SalePercentage = 20,
            WholesaleSalePercentage = 15,
            SpecialSalePercentage = 10,
            Iva = 19,
            Barcode = barcode
        };
    }

    private sealed class NoOpEventBus : Catalogo.Application.Abstractions.IEventBus
    {
        public Task PublishAsync<T>(T @event, string routingKey, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
