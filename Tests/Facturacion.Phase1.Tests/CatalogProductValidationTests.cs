using Catalogo.Application.DTOs;
using Catalogo.Application.Services;
using Catalogo.Application.Validation;
using Catalogo.Domain.Entities;
using Catalogo.Infrastructure.Data;
using Catalogo.Infrastructure.Repositories;
using Facturacion.Shared.Events;
using Facturacion.Shared.Tenant;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class CatalogProductValidationTests
{
    [Test]
    public void CreateValidator_RejectsMissingNameAndNegativePrice()
    {
        var validator = new CreateProductRequestValidator();
        var result = validator.Validate(new CreateProductRequest
        {
            Name = " ",
            Price = -1,
            SupplierProductCode = 1,
            InternalProductCode = 1
        });

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("nombre", StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("precio", StringComparison.OrdinalIgnoreCase)), Is.True);
        });
    }

    [Test]
    public async Task CreateAsync_RejectsUnknownCategoryForTenant()
    {
        var tenantContext = new TenantContext();
        tenantContext.Set(TenantDefaults.DefaultTenantId, "001");
        var options = new DbContextOptionsBuilder<CatalogoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new CatalogoDbContext(options, tenantContext);
        var service = CreateService(context);

        var exception = Assert.ThrowsAsync<ValidationException>(async () =>
            await service.CreateAsync(new CreateProductRequest
            {
                Name = "Gaseosa",
                Price = 1000,
                SupplierProductCode = 11,
                InternalProductCode = 22,
                CategoryId = Guid.NewGuid()
            }));

        Assert.That(exception!.Message, Does.Contain("categoría").IgnoreCase);
    }

    [Test]
    public async Task CreateAsync_PersistsVolumeAndSugar()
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
            Name = "Gaseosa",
            Price = 1000,
            SupplierProductCode = 11,
            InternalProductCode = 22,
            VolumeMl = 350,
            SugarGramsPer100Ml = 10,
            CategoryId = Catalogo.Infrastructure.Data.Configurations.CategoryConfiguration.DefaultCategoryId
        });

        Assert.Multiple(() =>
        {
            Assert.That(created.VolumeMl, Is.EqualTo(350m));
            Assert.That(created.SugarGramsPer100Ml, Is.EqualTo(10m));
            Assert.That(created.CategoryId, Is.EqualTo(Catalogo.Infrastructure.Data.Configurations.CategoryConfiguration.DefaultCategoryId));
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
        typeof(Category).GetProperty(nameof(Category.Id))!.SetValue(category, Catalogo.Infrastructure.Data.Configurations.CategoryConfiguration.DefaultCategoryId);
        category.AssignTenant(TenantDefaults.DefaultTenantId);
        return category;
    }

    private sealed class NoOpEventBus : Catalogo.Application.Abstractions.IEventBus
    {
        public Task PublishAsync<T>(T @event, string routingKey, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
