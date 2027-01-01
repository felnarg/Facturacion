using Facturacion.Shared.Tenant;
using Inventario.Application.Services;
using Inventario.Domain.Entities;
using Inventario.Infrastructure.Data;
using Inventario.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class StockMovementKardexTests
{
    [Test]
    public async Task IncreaseAndDecrease_WriteImmutableMovementsWithTenantIsolation()
    {
        var options = new DbContextOptionsBuilder<InventarioDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var tenantA = new TenantContext();
        tenantA.Set(TenantDefaults.DefaultTenantId, "001");
        await using var contextA = new InventarioDbContext(options, tenantA);
        var serviceA = new StockService(new StockRepository(contextA));
        var productId = Guid.NewGuid();
        await serviceA.CreateForProductAsync(productId);
        await serviceA.IncreaseAsync(productId, 5, Guid.NewGuid());
        await serviceA.DecreaseAsync(productId, 2, Guid.NewGuid());

        var movements = await serviceA.GetMovementsAsync(productId, null, null, 20);
        var stored = await contextA.StockMovements.FirstAsync();
        contextA.Entry(stored).State = EntityState.Modified;

        var tenantB = new TenantContext();
        tenantB.Set("8007654321", "001");
        await using var contextB = new InventarioDbContext(options, tenantB);
        var visibleToB = await contextB.StockMovements.CountAsync();

        Assert.Multiple(() =>
        {
            Assert.That(movements.Any(item => item.MovementType == StockMovementTypes.PurchaseIn), Is.True);
            Assert.That(movements.Any(item => item.MovementType == StockMovementTypes.SaleOut), Is.True);
            Assert.That(movements.First().BalanceAfter, Is.GreaterThanOrEqualTo(0));
            Assert.That(() => contextA.SaveChanges(), Throws.TypeOf<InvalidOperationException>());
            Assert.That(visibleToB, Is.EqualTo(0));
        });
    }
}
