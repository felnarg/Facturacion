using Facturacion.Shared.Dian;
using Facturacion.Shared.Events;
using Facturacion.Shared.Taxes;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Ventas.Application.Abstractions;
using Ventas.Application.DTOs;
using Ventas.Application.Options;
using Ventas.Application.Services;
using Ventas.Application.Validation;
using Ventas.Domain.Entities;
using Ventas.Domain.Repositories;

namespace Facturacion.Phase2.Tests;

[TestFixture]
public sealed class SaleServiceTests
{
    [Test]
    public async Task CreateAsync_PersistsServerCalculatedTaxesAndPublishesEnrichedEvent()
    {
        var productId = Guid.NewGuid();
        var repository = new InMemorySaleRepository();
        var eventBus = new CapturingEventBus();
        var service = new SaleService(
            repository,
            eventBus,
            new StubCatalogClient(productId),
            new CreateSaleRequestValidator(),
            Options.Create(new TaxOptions { IncbTarifaPorBolsa = 73m }));

        var sale = await service.CreateAsync(new CreateSaleRequest(
            [new CreateSaleItemRequest(productId, 2, 100m)],
            "efectivo",
            1m,
            "CC",
            "222222222222",
            RequestedDocumentType: "POS",
            PlasticBagCount: 2));

        var published = eventBus.Events.OfType<SaleCompleted>().Single();
        var expectedUnit = ColombianTaxCalculator.CalculateUnitPrice(1000m, 30m);
        var expectedLine = ColombianTaxCalculator.CalculateLine(expectedUnit, 2, 100m, 19m, 8m, 10m, 15m);

        Assert.Multiple(() =>
        {
            Assert.That(sale.Items, Has.Count.EqualTo(1));
            Assert.That(sale.Items[0].UnitPrice, Is.EqualTo(expectedUnit));
            Assert.That(sale.Items[0].IvaAmount, Is.EqualTo(expectedLine.Taxes.Single(t => t.Code == DianTaxCodes.Iva).Amount));
            Assert.That(sale.PlasticBagTaxAmount, Is.EqualTo(146m));
            Assert.That(sale.GrandTotal, Is.EqualTo(expectedLine.LineTotal + 146m));
            Assert.That(published.RequestedDocumentType, Is.EqualTo("POS"));
            Assert.That(published.Customer.IdentificationNumber, Is.EqualTo(ConsumidorFinal.IdentificationNumber));
            Assert.That(published.Items[0].Taxes.Any(t => t.Code == "34"), Is.True);
            Assert.That(published.Items[0].Taxes.Any(t => t.Code == "35"), Is.True);
            Assert.That(published.SoldAt.Offset, Is.EqualTo(TimeSpan.FromHours(-5)));
        });
    }

    private sealed class StubCatalogClient : ICatalogProductClient
    {
        private readonly Guid _productId;

        public StubCatalogClient(Guid productId) => _productId = productId;

        public Task<CatalogProductSnapshot?> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default)
        {
            if (productId != _productId)
            {
                return Task.FromResult<CatalogProductSnapshot?>(null);
            }

            return Task.FromResult<CatalogProductSnapshot?>(new CatalogProductSnapshot(
                _productId, "Gaseosa", 50001, 1000m, 30m, 25m, 20m, 19m, 8m, 10m, 15m));
        }
    }

    private sealed class InMemorySaleRepository : ISaleRepository
    {
        private readonly List<Sale> _sales = [];

        public Task AddAsync(Sale sale, CancellationToken cancellationToken = default)
        {
            _sales.Add(sale);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Sale>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<Sale>>(_sales);

        public Task<Sale?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_sales.FirstOrDefault(sale => sale.Id == id));
    }

    private sealed class CapturingEventBus : IEventBus
    {
        public List<object> Events { get; } = [];

        public Task PublishAsync<T>(T @event, string routingKey, CancellationToken cancellationToken = default)
        {
            Events.Add(@event!);
            return Task.CompletedTask;
        }
    }
}
