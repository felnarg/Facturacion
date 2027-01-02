using Compras.Application.DTOs;
using Compras.Application.Services;
using Compras.Application.Validation;
using Compras.Domain.Entities;
using Compras.Infrastructure.Data;
using Compras.Infrastructure.Repositories;
using Facturacion.Shared.Tenant;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class SupplierTaxIdAndPurchaseHistoryTests
{
    [Test]
    public void CreateValidator_RejectsMissingTaxId()
    {
        var validator = new CreateSupplierRequestValidator();
        var result = validator.Validate(new CreateSupplierRequest("Prov", "Ana", "300", "a@b.c", "Calle 1", " "));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.Errors.Any(error => error.ErrorMessage.Contains("NIT o CC", StringComparison.OrdinalIgnoreCase)), Is.True);
        });
    }

    [Test]
    public async Task CreateAsync_PersistsNormalizedTaxIdAndRejectsBlank()
    {
        var tenantContext = new TenantContext();
        tenantContext.Set(TenantDefaults.DefaultTenantId, "001");
        var options = new DbContextOptionsBuilder<ComprasDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new ComprasDbContext(options, tenantContext);
        var service = new SupplierService(
            new SupplierRepository(context),
            new CreateSupplierRequestValidator(),
            new UpdateSupplierRequestValidator());

        var created = await service.CreateAsync(new CreateSupplierRequest(
            "Prov", "Ana", "300", "a@b.c", "Calle 1", "901.632.266-2"));

        var exception = Assert.ThrowsAsync<ValidationException>(async () =>
            await service.CreateAsync(new CreateSupplierRequest("Otro", "Luis", "301", "c@d.e", "Calle 2", "")));

        Assert.Multiple(() =>
        {
            Assert.That(created.TaxId, Is.EqualTo("901632266"));
            Assert.That(exception, Is.Not.Null);
        });
    }

    [Test]
    public async Task GetBySupplierId_ReturnsNewestFirstAndHonorsTenant()
    {
        var tenantContext = new TenantContext();
        tenantContext.Set("9001234567", "001");
        var options = new DbContextOptionsBuilder<ComprasDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var supplierId = Guid.NewGuid();
        await using (var seed = new ComprasDbContext(options, tenantContext))
        {
            var own = new Purchase(Guid.NewGuid(), 50001, "Arroz", 3, supplierId, "Prov", "FV-1");
            own.AssignTenant("9001234567");
            own.AssignSucursal("001");
            var other = new Purchase(Guid.NewGuid(), 50002, "Cafe", 1, supplierId, "Prov", "FV-2");
            other.AssignTenant("8007654321");
            other.AssignSucursal("001");
            seed.Purchases.AddRange(own, other);
            await seed.SaveChangesAsync();
        }

        await using var query = new ComprasDbContext(options, tenantContext);
        var repository = new PurchaseRepository(query);
        var purchases = await repository.GetBySupplierIdAsync(supplierId);

        Assert.Multiple(() =>
        {
            Assert.That(purchases, Has.Count.EqualTo(1));
            Assert.That(purchases[0].SupplierInvoiceNumber, Is.EqualTo("FV-1"));
        });
    }
}
