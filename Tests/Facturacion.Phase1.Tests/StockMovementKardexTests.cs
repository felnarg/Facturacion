using Facturacion.Shared.Events;
using Facturacion.Shared.Tenant;
using Inventario.Application.Abstractions;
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
        var bus = new RecordingEventBus();
        var serviceA = new StockService(new StockRepository(contextA), bus);
        var productId = Guid.NewGuid();
        await serviceA.CreateForProductAsync(productId);
        await serviceA.IncreaseAsync(productId, 5, Guid.NewGuid(), 1250.50m);
        await serviceA.DecreaseAsync(productId, 2, Guid.NewGuid());

        var movements = await serviceA.GetMovementsAsync(productId, null, null, 20);
        var stored = await contextA.StockMovements.FirstAsync();
        contextA.Entry(stored).State = EntityState.Modified;
        var purchase = movements.Single(item => item.MovementType == StockMovementTypes.PurchaseIn);

        var tenantB = new TenantContext();
        tenantB.Set("8007654321", "001");
        await using var contextB = new InventarioDbContext(options, tenantB);
        var visibleToB = await contextB.StockMovements.CountAsync();

        Assert.Multiple(() =>
        {
            Assert.That(movements.Any(item => item.MovementType == StockMovementTypes.PurchaseIn), Is.True);
            Assert.That(movements.Any(item => item.MovementType == StockMovementTypes.SaleOut), Is.True);
            Assert.That(purchase.UnitCost, Is.EqualTo(1250.50m));
            Assert.That(() => contextA.SaveChanges(), Throws.TypeOf<InvalidOperationException>());
            Assert.That(visibleToB, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task Sale_AllowsNegativeStockAndPublishesWarning()
    {
        var options = new DbContextOptionsBuilder<InventarioDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var tenant = new TenantContext();
        tenant.Set(TenantDefaults.DefaultTenantId, "001");
        await using var context = new InventarioDbContext(options, tenant);
        var bus = new RecordingEventBus();
        var service = new StockService(new StockRepository(context), bus);
        var productId = Guid.NewGuid();
        var saleId = Guid.NewGuid();

        await service.CreateForProductAsync(productId);
        await service.IncreaseAsync(productId, 1, Guid.NewGuid(), 800m);
        var afterSale = await service.DecreaseAsync(productId, 3, saleId, "Arroz", "1001");
        var movements = await service.GetMovementsAsync(productId, null, null, 20);
        var saleMovement = movements.Single(item => item.MovementType == StockMovementTypes.SaleOut);
        var purchased = movements.Where(item => item.QuantityDelta > 0).Sum(item => item.QuantityDelta);
        var sold = movements.Where(item => item.QuantityDelta < 0).Sum(item => -item.QuantityDelta);

        Assert.Multiple(() =>
        {
            Assert.That(afterSale, Is.Not.Null);
            Assert.That(afterSale!.Quantity, Is.EqualTo(-2));
            Assert.That(saleMovement.QuantityDelta, Is.EqualTo(-3));
            Assert.That(saleMovement.BalanceAfter, Is.EqualTo(-2));
            Assert.That(0 + purchased - sold, Is.EqualTo(afterSale.Quantity));
            Assert.That(bus.Published.Any(item => item.RoutingKey == "inventory.negative-stock"), Is.True);
            Assert.That(bus.Published.Select(item => item.Event).OfType<NegativeStockDetected>().Single().ResultingStock, Is.EqualTo(-2));
        });
    }

    private sealed class RecordingEventBus : IEventBus
    {
        public List<(object Event, string RoutingKey)> Published { get; } = [];

        public Task PublishAsync<T>(T @event, string routingKey, CancellationToken cancellationToken = default)
        {
            Published.Add((@event!, routingKey));
            return Task.CompletedTask;
        }
    }
}
