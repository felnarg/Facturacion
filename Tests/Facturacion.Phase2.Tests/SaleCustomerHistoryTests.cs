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
public sealed class SaleCustomerHistoryTests
{
    [Test]
    public async Task GetByCustomerAsync_ReturnsNewestSaleForIdentification()
    {
        var productId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var repository = new InMemorySaleRepository();
        var service = new SaleService(
            repository,
            new CapturingEventBus(),
            new StubCatalogClient(productId),
            new CreateSaleRequestValidator(),
            Options.Create(new TaxOptions()));

        await service.CreateAsync(new CreateSaleRequest(
            [new CreateSaleItemRequest(productId, 1, 0m)],
            "efectivo",
            1m,
            "CC",
            "1234567890",
            ClienteId: customerId,
            CustomerName: "Ana"));

        await Task.Delay(5);

        await service.CreateAsync(new CreateSaleRequest(
            [new CreateSaleItemRequest(productId, 2, 0m)],
            "efectivo",
            1m,
            "CC",
            "1234567890",
            ClienteId: customerId,
            CustomerName: "Ana"));

        var history = await service.GetByCustomerAsync(customerId, "1234567890");
        var other = await service.GetByCustomerAsync(null, "999");

        Assert.Multiple(() =>
        {
            Assert.That(history, Has.Count.EqualTo(2));
            Assert.That(history[0].CreatedAt, Is.GreaterThanOrEqualTo(history[1].CreatedAt));
            Assert.That(history[0].CustomerIdentification, Is.EqualTo("1234567890"));
            Assert.That(other, Is.Empty);
        });
    }

    private sealed class StubCatalogClient : ICatalogProductClient
    {
        private readonly Guid _productId;

        public StubCatalogClient(Guid productId)
        {
            _productId = productId;
        }

        public Task<CatalogProductSnapshot?> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default)
        {
            if (productId != _productId)
            {
                return Task.FromResult<CatalogProductSnapshot?>(null);
            }

            return Task.FromResult<CatalogProductSnapshot?>(new CatalogProductSnapshot(
                _productId, "Gaseosa", 50001, 1000m, 30m, 25m, 20m, 19m, 8m, 10m, 15m, 350m, 10m));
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

        public Task<IReadOnlyList<Sale>> GetByCustomerAsync(
            Guid? customerId,
            string? identification,
            CancellationToken cancellationToken = default)
        {
            var matches = _sales.Where(sale =>
                    (customerId is { } id && id != Guid.Empty && sale.ClienteId == id) ||
                    (!string.IsNullOrWhiteSpace(identification) &&
                     sale.CustomerIdentification == identification.Trim()))
                .OrderByDescending(sale => sale.CreatedAt)
                .ToList();
            return Task.FromResult<IReadOnlyList<Sale>>(matches);
        }

        public Task<Sale?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_sales.FirstOrDefault(sale => sale.Id == id));
    }

    private sealed class CapturingEventBus : IEventBus
    {
        public Task PublishAsync<T>(T @event, string routingKey, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
