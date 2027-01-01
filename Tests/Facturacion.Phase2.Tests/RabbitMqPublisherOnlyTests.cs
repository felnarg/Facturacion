using System.Text.Json;
using Facturacion.Shared.Dian;
using Facturacion.Shared.Events;
using Facturacion.Shared.Tenant;
using FacturacionElectronica.Application.Services;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Enums;
using FacturacionElectronica.Domain.ValueObjects;
using FacturacionElectronica.Infrastructure.Data;
using FacturacionElectronica.Infrastructure.EventBus;
using FacturacionElectronica.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Facturacion.Phase2.Tests;

[TestFixture]
public sealed class RabbitMqPublisherOnlyTests
{
    [Test]
    public void PublisherOnlyEventBus_DoesNotConsumeFacturacionElectronicaQueue()
    {
        using var bus = new RabbitMQEventBus(
            hostName: "localhost",
            userName: "guest",
            password: "guest",
            exchangeName: "facturacion.events",
            queueName: SaleCompletedConsumer.EventsQueueName);

        var publisher = new IntegrationEventPublisher(bus);

        Assert.Multiple(() =>
        {
            Assert.That(publisher, Is.Not.Null);
            Assert.That(bus.IsConsuming, Is.False);
            Assert.That(SaleCompletedConsumer.EventsQueueName, Is.EqualTo("facturacion.electronica.events"));
            Assert.That(SaleCompletedConsumer.SaleCompletedRoutingKey, Is.EqualTo("sale.completed"));
        });
    }

    [Test]
    public async Task SaleCompletedConsumer_CreatesFevAndPosDocumentsFromConsecutiveEvents()
    {
        var fixture = await TestFixture.CreateAsync();
        var fevSale = CreateSale("FEV") with
        {
            Customer = new SaleCustomer(null, "NIT", "8001234567", "CLIENTE EMPRESARIAL SAS", "compras@clienteempresarial.com")
        };
        var posSale = CreateSale("POS");

        var fevPayload = JsonSerializer.SerializeToUtf8Bytes(fevSale, fevSale.GetType());
        var posPayload = JsonSerializer.SerializeToUtf8Bytes(posSale, posSale.GetType());

        var parsedFev = SaleCompletedConsumer.ParseSaleCompleted(fevPayload);
        var parsedPos = SaleCompletedConsumer.ParseSaleCompleted(posPayload);

        Assert.That(parsedFev, Is.Not.Null);
        Assert.That(parsedPos, Is.Not.Null);

        var fevDocument = await fixture.Service.CreateFromSaleAsync(parsedFev!);
        var posDocument = await fixture.Service.CreateFromSaleAsync(parsedPos!);
        var count = await fixture.Context.DocumentosElectronicos.CountAsync();

        Assert.Multiple(() =>
        {
            Assert.That(parsedFev!.RequestedDocumentType, Is.EqualTo("FEV"));
            Assert.That(parsedPos!.RequestedDocumentType, Is.EqualTo("POS"));
            Assert.That(fevDocument.TipoDocumento, Is.EqualTo(TipoDocumento.FacturaElectronica));
            Assert.That(posDocument.TipoDocumento, Is.EqualTo(TipoDocumento.DocumentoEquivalentePos));
            Assert.That(fevDocument.NumeroDocumento, Does.StartWith("SETP"));
            Assert.That(posDocument.NumeroDocumento, Does.StartWith("POS"));
            Assert.That(count, Is.EqualTo(2));
        });
    }

    private static SaleCompleted CreateSale(string documentType)
    {
        return new SaleCompleted(
            Guid.NewGuid(),
            [
                new SaleItem(Guid.NewGuid(), 1)
                {
                    ProductCode = "50001",
                    ProductName = "Gaseosa",
                    UnitPrice = 1000m,
                    Discount = 0m,
                    Subtotal = 1000m,
                    TotalTaxes = 190m,
                    LineTotal = 1190m,
                    Taxes = [new SaleItemTax(DianTaxCodes.Iva, DianTaxCodes.IvaNombre, 19m, 1000m, 190m)]
                }
            ])
        {
            TenantId = TenantDefaults.DefaultTenantId,
            SucursalId = "001",
            RequestedDocumentType = documentType,
            Customer = SaleCustomer.ConsumidorFinal(),
            Payment = SalePayment.Cash(),
            Totals = new SaleTotals(1000m, 0m, 190m, 1190m),
            SoldAt = new DateTimeOffset(2027, 1, 1, 15, 37, 0, TimeSpan.FromHours(-5))
        };
    }

    private sealed class TestFixture
    {
        public required ApplicationDbContext Context { get; init; }
        public required SaleCompletedDocumentService Service { get; init; }

        public static async Task<TestFixture> CreateAsync()
        {
            var tenantContext = new TenantContext();
            tenantContext.Set(TenantDefaults.DefaultTenantId, "001");
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            var context = new ApplicationDbContext(options, tenantContext);
            await SeedTenantAsync(context);

            var service = new SaleCompletedDocumentService(
                new DocumentoElectronicoRepository(context),
                new EmisorRepository(context),
                new ClienteRepository(context),
                new NumeracionDocumentoRepository(context),
                new UnitOfWork(context),
                tenantContext);

            return new TestFixture { Context = context, Service = service };
        }

        private static async Task SeedTenantAsync(ApplicationDbContext context)
        {
            var tenantId = TenantDefaults.DefaultTenantId;
            var emisor = new Emisor(
                tenantId,
                "EMPRESA DE PRUEBA SAS",
                TipoPersona.PersonaJuridica,
                TipoResponsabilidadFiscal.ResponsableIVA,
                new Direccion("Carrera 10", "25-30", "Bogotá", "Bogotá D.C.", "Colombia"),
                new InformacionContacto("6011234567", "contacto@empresadeprueba.com"),
                "RES-2026-001234",
                DateTime.UtcNow.Date,
                "SW123",
                "PIN123");
            emisor.AssignTenant(tenantId);
            emisor.ActualizarCertificado("cert", "clave");

            var consumidor = new Cliente(
                ConsumidorFinal.IdentificationNumber,
                ConsumidorFinal.Name,
                TipoPersona.PersonaNatural,
                TipoResponsabilidadFiscal.NoResponsableIVA,
                new Direccion("Carrera 15", "45-50", "Bogotá", "Bogotá D.C.", "Colombia"),
                new InformacionContacto("6015555555", ConsumidorFinal.Email));
            consumidor.AssignTenant(tenantId);

            context.Emisores.Add(emisor);
            context.Clientes.Add(consumidor);
            await context.SaveChangesAsync();

            var inicio = DateTime.UtcNow.Date;
            var factura = new NumeracionDocumento("SETP", 1, 100000, inicio, inicio.AddYears(1), TipoDocumento.FacturaElectronica, "RES-FE", tenantId, "fc8eac422eba16e22ffd8c6f94b3f40a6e38162c");
            var pos = new NumeracionDocumento("POS", 1, 100000, inicio, inicio.AddYears(1), TipoDocumento.DocumentoEquivalentePos, "RES-POS", tenantId, "fc8eac422eba16e22ffd8c6f94b3f40a6e38162c");
            factura.AssignTenant(tenantId);
            pos.AssignTenant(tenantId);
            context.NumeracionesDocumentos.AddRange(factura, pos);
            await context.SaveChangesAsync();
        }
    }
}
