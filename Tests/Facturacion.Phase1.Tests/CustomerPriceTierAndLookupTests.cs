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
        var withoutDv = await serviceA.GetByIdentificationAsync("901632266");
        var cc = await SeedNaturalCustomerAsync(dbA, "1112967119");
        var foundCc = await serviceA.GetByIdentificationAsync("1112967119");
        var partial = await serviceA.GetByIdentificationAsync("90163226");
        var missing = await serviceA.GetByIdentificationAsync("0000000000");
        var searchWithDv = await serviceA.SearchAsync("901632266-2");

        var tenantB = new TenantContext();
        tenantB.Set("8007654321", "001");
        await using var dbB = new ClientesDbContext(options, tenantB);
        var leaked = await new CustomerRepository(dbB).GetByIdentificationAsync("901632266");

        Assert.Multiple(() =>
        {
            Assert.That(found, Is.Not.Null);
            Assert.That(found!.IdentificationNumber, Is.EqualTo("901632266"));
            Assert.That(found.PriceTier, Is.EqualTo(PriceTier.Mayor));
            Assert.That(withoutDv, Is.Not.Null);
            Assert.That(withoutDv!.Id, Is.EqualTo(found.Id));
            Assert.That(cc, Is.Not.Null);
            Assert.That(foundCc, Is.Not.Null);
            Assert.That(foundCc!.IdentificationNumber, Is.EqualTo("1112967119"));
            Assert.That(partial, Is.Null);
            Assert.That(missing, Is.Null);
            Assert.That(searchWithDv, Has.Count.EqualTo(1));
            Assert.That(leaked, Is.Null);
        });
    }

    [Test]
    public async Task CreateAndUpdate_PersistsDetalMayorAndEspecialPriceTiers()
    {
        var options = new DbContextOptionsBuilder<ClientesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var tenant = new TenantContext();
        tenant.Set("901632266", "001");
        await using var db = new ClientesDbContext(options, tenant);
        var service = new CustomerService(new CustomerRepository(db), new SilentEventBus());

        var detal = await service.CreateAsync(BuildCreateRequest("Cliente Detal", "detal@tienda.test", "1001", PriceTier.Detal));
        var mayor = await service.CreateAsync(BuildCreateRequest("Cliente Mayor", "mayor@tienda.test", "1002", PriceTier.Mayor));
        var especial = await service.CreateAsync(BuildCreateRequest("Cliente Especial", "especial@tienda.test", "1003", PriceTier.Especial));
        var updated = await service.UpdateAsync(
            detal.Id,
            new UpdateCustomerRequest(
                detal.Name,
                detal.Email,
                detal.City,
                detal.Phone,
                detal.Address,
                detal.Type,
                detal.IdentificationType,
                detal.IdentificationNumber,
                false,
                0,
                0,
                PriceTier.Mayor));
        var listed = await service.GetAllAsync();
        var lookedUpMayor = await service.GetByIdentificationAsync("1002");
        var lookedUpEspecial = await service.GetByIdentificationAsync("1003");

        Assert.Multiple(() =>
        {
            Assert.That(detal, Is.Not.Null);
            Assert.That(detal.PriceTier, Is.EqualTo(PriceTier.Detal));
            Assert.That(mayor.PriceTier, Is.EqualTo(PriceTier.Mayor));
            Assert.That(especial.PriceTier, Is.EqualTo(PriceTier.Especial));
            Assert.That(updated, Is.Not.Null);
            Assert.That(updated!.PriceTier, Is.EqualTo(PriceTier.Mayor));
            Assert.That(listed.Single(customer => customer.Id == mayor.Id).PriceTier, Is.EqualTo(PriceTier.Mayor));
            Assert.That(lookedUpMayor, Is.Not.Null);
            Assert.That(lookedUpMayor!.PriceTier, Is.EqualTo(PriceTier.Mayor));
            Assert.That(lookedUpEspecial, Is.Not.Null);
            Assert.That(lookedUpEspecial!.PriceTier, Is.EqualTo(PriceTier.Especial));
        });
    }

    private static CreateCustomerRequest BuildCreateRequest(
        string name,
        string email,
        string identification,
        PriceTier priceTier)
    {
        return new CreateCustomerRequest(
            name,
            email,
            "Bogotá",
            "3000000000",
            "Calle 1",
            CustomerType.Natural,
            IdentificationType.CC,
            identification,
            false,
            0,
            0,
            priceTier);
    }

    private static async Task<Customer> SeedNaturalCustomerAsync(ClientesDbContext db, string identification)
    {
        var customer = new Customer(
            "Cliente CC",
            $"cc.{identification}@tienda.test",
            "Bogotá",
            "3001112233",
            "Calle 2",
            CustomerType.Natural,
            IdentificationType.CC,
            identification);
        customer.AssignTenant("901632266");
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return customer;
    }

    private sealed class SilentEventBus : Clientes.Application.Abstractions.IEventBus
    {
        public Task PublishAsync<T>(T @event, string routingKey, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
