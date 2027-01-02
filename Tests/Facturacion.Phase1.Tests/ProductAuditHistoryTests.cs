using Catalogo.Application.DTOs;
using Catalogo.Application.Services;
using Catalogo.Application.Validation;
using Catalogo.Domain.Entities;
using Catalogo.Infrastructure.Data;
using Catalogo.Infrastructure.Data.Configurations;
using Catalogo.Infrastructure.Repositories;
using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class ProductAuditHistoryTests
{
    [Test]
    public async Task CreateAndUpdate_WriteImmutableTenantScopedHistory()
    {
        var tenantContext = new TenantContext();
        tenantContext.Set(TenantDefaults.DefaultTenantId, "001");
        var options = new DbContextOptionsBuilder<CatalogoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new CatalogoDbContext(options, tenantContext);
        context.Categories.Add(CreateSeedCategory());
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var created = await service.CreateAsync(new CreateProductRequest
        {
            Name = "Arroz",
            Price = 2000,
            SupplierProductCode = 11,
            InternalProductCode = 22,
            SalePercentage = 20,
            WholesaleSalePercentage = 15,
            SpecialSalePercentage = 10,
            Iva = 19,
            CategoryId = CategoryConfiguration.DefaultCategoryId
        });

        await service.UpdateAsync(created.Id, new UpdateProductRequest
        {
            Name = "Arroz premium",
            Description = "Grano largo",
            Price = 2500,
            SupplierProductCode = 11,
            InternalProductCode = 22,
            SalePercentage = 25,
            WholesaleSalePercentage = 15,
            SpecialSalePercentage = 10,
            Iva = 19,
            CategoryId = CategoryConfiguration.DefaultCategoryId
        });

        var history = await service.GetHistoryAsync(created.Id);
        var otherTenant = new TenantContext();
        otherTenant.Set("8007654321", "001");
        await using var otherContext = new CatalogoDbContext(options, otherTenant);
        var leaked = await otherContext.ProductAuditLogs.ToListAsync();
        var updated = history![0];

        Assert.Multiple(() =>
        {
            Assert.That(history, Is.Not.Null);
            Assert.That(history, Has.Count.EqualTo(2));
            Assert.That(updated.Action, Is.EqualTo("Updated"));
            Assert.That(updated.Changes.Any(change => change.Field == "Name" && change.NewValue == "Arroz premium"), Is.True);
            Assert.That(updated.Changes.Any(change => change.Field == "Description" && change.NewValue == "Grano largo"), Is.True);
            Assert.That(updated.Changes.Any(change => change.Field == "CostPrice"), Is.True);
            Assert.That(updated.Changes.Any(change => change.Field == "RetailPrice"), Is.True);
            Assert.That(updated.Changes.Any(change => change.OldValue == change.NewValue), Is.False);
            Assert.That(updated.Changes.Any(change => change.Field == "Iva" || change.Field == "VatRate" && change.OldValue == change.NewValue), Is.False);
            Assert.That(history[1].Action, Is.EqualTo("Created"));
            Assert.That(updated.ChangedBy, Is.EqualTo("sistema"));
            Assert.That(leaked, Is.Empty);
        });
    }

    [Test]
    public async Task DescriptionOnlyUpdate_RecordsDescriptionAndSkipsUnchangedFields()
    {
        var tenantContext = new TenantContext();
        tenantContext.Set(TenantDefaults.DefaultTenantId, "001");
        var options = new DbContextOptionsBuilder<CatalogoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new CatalogoDbContext(options, tenantContext);
        context.Categories.Add(CreateSeedCategory());
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var created = await service.CreateAsync(new CreateProductRequest
        {
            Name = "Cafe",
            Description = "Molido",
            Price = 3000,
            SupplierProductCode = 31,
            InternalProductCode = 32,
            SalePercentage = 20,
            WholesaleSalePercentage = 15,
            SpecialSalePercentage = 10,
            Iva = 19,
            CategoryId = CategoryConfiguration.DefaultCategoryId
        });

        await service.UpdateAsync(created.Id, new UpdateProductRequest
        {
            Name = "Cafe",
            Description = "Molido premium",
            Price = 3000,
            SupplierProductCode = 31,
            InternalProductCode = 32,
            SalePercentage = 20,
            WholesaleSalePercentage = 15,
            SpecialSalePercentage = 10,
            Iva = 19,
            CategoryId = CategoryConfiguration.DefaultCategoryId
        });

        var history = await service.GetHistoryAsync(created.Id);
        var updated = history![0];

        Assert.Multiple(() =>
        {
            Assert.That(history, Has.Count.EqualTo(2));
            Assert.That(updated.Action, Is.EqualTo("Updated"));
            Assert.That(updated.Changes, Has.Count.EqualTo(1));
            Assert.That(updated.Changes[0].Field, Is.EqualTo("Description"));
            Assert.That(updated.Changes[0].OldValue, Is.EqualTo("Molido"));
            Assert.That(updated.Changes[0].NewValue, Is.EqualTo("Molido premium"));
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

    private static Category CreateSeedCategory()
    {
        var category = new Category("General");
        typeof(Category).GetProperty(nameof(Category.Id))!.SetValue(category, CategoryConfiguration.DefaultCategoryId);
        category.AssignTenant(TenantDefaults.DefaultTenantId);
        return category;
    }

    private sealed class NoOpEventBus : Catalogo.Application.Abstractions.IEventBus
    {
        public Task PublishAsync<T>(T @event, string routingKey, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
