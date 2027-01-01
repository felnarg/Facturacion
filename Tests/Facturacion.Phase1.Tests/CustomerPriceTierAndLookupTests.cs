using Clientes.Application.DTOs;
using Clientes.Application.Services;
using Clientes.Domain.Entities;
using Clientes.Infrastructure.Data;
using Clientes.Infrastructure.Repositories;
using Facturacion.Shared.Customers;
using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class CustomerPriceTierAndLookupTests
{
    [Test]
    public void IdentificationNormalizer_StripsNitCheckDigitAndSeparators()
    {
        Assert.Multiple(() =>
        {
            Assert.That(IdentificationNormalizer.Normalize("901.632.266-2"), Is.EqualTo("901632266"));
            Assert.That(IdentificationNormalizer.ExactEquals("901632266-2", "901632266"), Is.True);
            Assert.That(IdentificationNormalizer.ExactEquals("901632266", "90163226"), Is.False);
        });
    }

    [Test]
    public void Customer_DefaultsPriceTierToDetal()
    {
        var customer = new Customer(
            "Ana Lopez",
            "ana.lopez@empresa.com",
            "Bogotá",
            "3000000000",
            "Calle 1",
            CustomerType.Natural,
            IdentificationType.CC,
            "1234567890");

        Assert.That(customer.PriceTier, Is.EqualTo(PriceTier.Detal));
    }

    [Test]
    public async Task GetByIdentification_IsExactTenantScopedAndIgnoresNitDv()
    {
        var options = new DbContextOptionsBuilder<ClientesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var tenantA = new TenantContext();
        tenantA.Set("901632266", "001");
        await using var dbA = new ClientesDbContext(options, tenantA);
        var customer = new Customer(
            "Naranjo SAS",
            "compras@naranjo.test",
            "Bogotá",
            "6010000000",
            "Calle 10",
            CustomerType.Juridica,
            IdentificationType.NIT,
            "901632266-2",
            priceTier: PriceTier.Mayor);
        customer.AssignTenant("901632266");
        dbA.Customers.Add(customer);
        await dbA.SaveChangesAsync();

        var serviceA = new CustomerService(new CustomerRepository(dbA), new SilentEventBus());
        var found = await serviceA.GetByIdentificationAsync("901.632.266-2");
        var partial = await serviceA.GetByIdentificationAsync("90163226");

        var tenantB = new TenantContext();
        tenantB.Set("8007654321", "001");
        await using var dbB = new ClientesDbContext(options, tenantB);
        var leaked = await new CustomerRepository(dbB).GetByIdentificationAsync("901632266");

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.Not.Null);
            Assert.That(found!.IdentificationNumber, Is.EqualTo("901632266"));
            Assert.That(found.PriceTier, Is.EqualTo(PriceTier.Mayor));
            Assert.That(partial, Is.Null);
            Assert.That(leaked, Is.Null);
        });
    }

    private sealed class SilentEventBus : Clientes.Application.Abstractions.IEventBus
    {
        public Task PublishAsync<T>(T @event, string routingKey, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
