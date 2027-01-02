using Compras.Application.DTOs;
using Compras.Application.Services;
using Compras.Application.Validation;
using Compras.Domain.Entities;
using Compras.Infrastructure.Data;
using Compras.Infrastructure.Repositories;
using Facturacion.Shared.Events;
using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class PurchaseUnitCostTests
{
    [Test]
    public async Task CreateAndReceive_PersistUnitCostAndPublishIt()
    {
        var tenantContext = new TenantContext();
        tenantContext.Set(TenantDefaults.DefaultTenantId, "001");
        var options = new DbContextOptionsBuilder<ComprasDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new ComprasDbContext(options, tenantContext);

        var supplier = new Supplier("Prov", "Ana", "300", "a@b.c", "Calle 1", "900111222");
        supplier.AssignTenant(TenantDefaults.DefaultTenantId);
        context.Suppliers.Add(supplier);
        await context.SaveChangesAsync();

        var bus = new RecordingEventBus();
        var service = new PurchaseService(
            new PurchaseRepository(context),
            new SupplierRepository(context),
            bus,
            new CreatePurchaseRequestValidator());

        var created = await service.CreateAsync(new CreatePurchaseRequest(
            Guid.NewGuid(),
            1001,
            "Arroz",
            4,
            supplier.Id,
            "FV-88",
            20,
            20,
            1575.25m));

        var received = await service.MarkReceivedAsync(created.Id);
        var published = bus.Published.Select(item => item.Event).OfType<StockReceived>().Single();

        Assert.Multiple(() =>
        {
            Assert.That(created.UnitCost, Is.EqualTo(1575.25m));
            Assert.That(received, Is.Not.Null);
            Assert.That(received!.UnitCost, Is.EqualTo(1575.25m));
            Assert.That(published.UnitCost, Is.EqualTo(1575.25m));
            Assert.That(published.Quantity, Is.EqualTo(4));
        });
    }

    private sealed class RecordingEventBus : Compras.Application.Abstractions.IEventBus
    {
        public List<(object Event, string RoutingKey)> Published { get; } = [];

        public Task PublishAsync<T>(T @event, string routingKey, CancellationToken cancellationToken = default)
        {
            Published.Add((@event!, routingKey));
            return Task.CompletedTask;
        }
    }
}
