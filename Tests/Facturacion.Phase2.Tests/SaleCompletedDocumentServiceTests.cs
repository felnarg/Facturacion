using Facturacion.Shared.Dian;
using Facturacion.Shared.Events;
using Facturacion.Shared.Tenant;
using FacturacionElectronica.Application.Services;
using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.Enums;
using FacturacionElectronica.Domain.ValueObjects;
using FacturacionElectronica.Infrastructure.Data;
using FacturacionElectronica.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Facturacion.Phase2.Tests;

[TestFixture]
public sealed class SaleCompletedDocumentServiceTests
{
    [Test]
    public async Task CreateFromSale_CreatesPosDocumentWithTaxesAndPaymentMeans()
    {
        var fixture = await TestFixture.CreateAsync(TenantDefaults.DefaultTenantId);
        var sale = CreateSale("POS", DianPaymentCatalog.TarjetaDebito, includeHealthyTaxes: true);

        var document = await fixture.Service.CreateFromSaleAsync(sale);

        Assert.Multiple(() =>
        {
            Assert.That(document.SaleId, Is.EqualTo(sale.SaleId));
            Assert.That(document.TipoDocumento, Is.EqualTo(TipoDocumento.DocumentoEquivalentePos));
            Assert.That(document.Estado, Is.EqualTo(EstadoDocumento.Borrador));
            Assert.That(document.ClienteId, Is.EqualTo(ConsumidorFinal.IdentificationNumber));
            Assert.That(document.PaymentMeansCode, Is.EqualTo(DianPaymentCatalog.TarjetaDebito));
            Assert.That(document.Items, Has.Count.EqualTo(2));
            Assert.That(document.Impuestos.Any(i => i.CodigoTributo == DianTaxCodes.Iva), Is.True);
            Assert.That(document.Impuestos.Any(i => i.CodigoTributo == DianTaxCodes.Inc), Is.True);
            Assert.That(document.Impuestos.Any(i => i.CodigoTributo == DianTaxCodes.Ibua), Is.True);
            Assert.That(document.Impuestos.Any(i => i.CodigoTributo == DianTaxCodes.Icui), Is.True);
            Assert.That(document.Impuestos.Any(i => i.CodigoTributo == DianTaxCodes.IncBolsas), Is.True);
            Assert.That(document.Pagos.Single().PaymentMeansCode, Is.EqualTo(DianPaymentCatalog.TarjetaDebito));
        });
    }

    [Test]
    public async Task CreateFromSale_PersistsEachSplitPaymentOnTheDocument()
    {
        var fixture = await TestFixture.CreateAsync(TenantDefaults.DefaultTenantId);
        var sale = CreateSale("FEV", DianPaymentCatalog.Efectivo, includeHealthyTaxes: false) with
        {
            Payments =
            [
                new SalePaymentSplit("1", "efectivo", DianPaymentCatalog.Efectivo, "Efectivo", 400m),
                new SalePaymentSplit("2", "credito", DianPaymentCatalog.InstrumentoNoDefinido, "Crédito", 863m)
            ]
        };

        var document = await fixture.Service.CreateFromSaleAsync(sale);

        Assert.Multiple(() =>
        {
            Assert.That(document.Pagos, Has.Count.EqualTo(2));
            Assert.That(document.Pagos.Any(pago => pago.MetodoPago == "Efectivo" && pago.Valor.Valor == 400m), Is.True);
            Assert.That(document.Pagos.Any(pago => pago.MetodoPago == "Crédito" && pago.Valor.Valor == 863m), Is.True);
        });
    }

    [Test]
    public async Task CreateFromSale_DefaultsEmptyDocumentTypeToFev()
    {
        var fixture = await TestFixture.CreateAsync(TenantDefaults.DefaultTenantId);
        var sale = CreateSale("", DianPaymentCatalog.Efectivo, includeHealthyTaxes: false);

        var document = await fixture.Service.CreateFromSaleAsync(sale);

        Assert.Multiple(() =>
        {
            Assert.That(document.TipoDocumento, Is.EqualTo(TipoDocumento.FacturaElectronica));
            Assert.That(document.ClienteId, Is.EqualTo(ConsumidorFinal.IdentificationNumber));
        });
    }

    [Test]
    public async Task CreateFromSale_DoesNotDuplicateBagLineWhenItemsAlreadyIncludeBags()
    {
        var fixture = await TestFixture.CreateAsync(TenantDefaults.DefaultTenantId);
        var sale = CreateSale("FEV", DianPaymentCatalog.Efectivo, includeHealthyTaxes: false) with
        {
            Items =
            [
                new SaleItem(Guid.NewGuid(), 1)
                {
                    ProductCode = "50001",
                    ProductName = "Gaseosa",
                    UnitPrice = 1000m,
                    Subtotal = 1000m,
                    TotalTaxes = 190m,
                    LineTotal = 1190m,
                    Taxes = [new SaleItemTax(DianTaxCodes.Iva, DianTaxCodes.IvaNombre, 19m, 1000m, 190m)]
                },
                new SaleItem(Guid.NewGuid(), 2)
                {
                    ProductCode = "BOLSA-PEQ",
                    ProductName = "Bolsa plástica pequeña",
                    UnitPrice = 80m,
                    Subtotal = 160m,
                    TotalTaxes = 146m,
                    LineTotal = 306m,
                    Taxes =
                    [
                        new SaleItemTax(DianTaxCodes.Iva, DianTaxCodes.IvaNombre, 0m, 160m, 0m),
                        new SaleItemTax(DianTaxCodes.IncBolsas, DianTaxCodes.IncBolsasNombre, 73m, 2m, 146m)
                        {
                            PerUnitAmount = 73m,
                            BaseUnitMeasure = 1m,
                            UnitCode = "94"
                        }
                    ]
                }
            ],
            PlasticBagCount = 2,
            PlasticBagRate = 73m,
            PlasticBagTaxAmount = 146m
        };

        var document = await fixture.Service.CreateFromSaleAsync(sale);
        Assert.Multiple(() =>
        {
            Assert.That(document.Items, Has.Count.EqualTo(2));
            Assert.That(document.Items.Count(item => item.Codigo == "BOLSA"), Is.EqualTo(0));
            Assert.That(document.Impuestos.Count(i => i.CodigoTributo == DianTaxCodes.IncBolsas), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task CreateFromSale_CreatesFevDocumentForIdentifiedCustomer()
    {
        var fixture = await TestFixture.CreateAsync(TenantDefaults.DefaultTenantId);
        var sale = CreateSale("FEV", DianPaymentCatalog.Efectivo, includeHealthyTaxes: false) with
        {
            Customer = new SaleCustomer(null, "NIT", "8001234567", "CLIENTE EMPRESARIAL SAS", "compras@clienteempresarial.com")
        };

        var document = await fixture.Service.CreateFromSaleAsync(sale);

        Assert.Multiple(() =>
        {
            Assert.That(document.TipoDocumento, Is.EqualTo(TipoDocumento.FacturaElectronica));
            Assert.That(document.RequestedDocumentType, Is.EqualTo("FEV"));
            Assert.That(document.ClienteId, Is.EqualTo("8001234567"));
            Assert.That(document.Estado, Is.EqualTo(EstadoDocumento.Borrador));
        });
    }

    [Test]
    public void CreateFromSale_NullItems_ThrowsArgumentExceptionWithoutNullReference()
    {
        Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            var fixture = await TestFixture.CreateAsync(TenantDefaults.DefaultTenantId);
            var sale = CreateSale("POS", DianPaymentCatalog.Efectivo, includeHealthyTaxes: false) with
            {
                Items = null!
            };

            await fixture.Service.CreateFromSaleAsync(sale);
        });
    }

    [Test]
    public void CreateFromSale_EmptyItems_ThrowsArgumentExceptionWithoutNullReference()
    {
        Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            var fixture = await TestFixture.CreateAsync(TenantDefaults.DefaultTenantId);
            var sale = CreateSale("POS", DianPaymentCatalog.Efectivo, includeHealthyTaxes: false) with
            {
                Items = []
            };

            await fixture.Service.CreateFromSaleAsync(sale);
        });
    }

    [Test]
    public async Task CreateFromSale_PersistsPagoObservacionesAsEmptyString()
    {
        var fixture = await TestFixture.CreateAsync(TenantDefaults.DefaultTenantId);
        var sale = CreateSale("POS", DianPaymentCatalog.Efectivo, includeHealthyTaxes: false);

        var document = await fixture.Service.CreateFromSaleAsync(sale);
        var pago = document.Pagos.Single();

        Assert.Multiple(() =>
        {
            Assert.That(pago.Observaciones, Is.EqualTo(string.Empty));
            Assert.That(pago.Observaciones, Is.Not.Null);
        });
    }

    [Test]
    public async Task CreateFromSale_IsIdempotentForSameTenantAndSale()
    {
        var fixture = await TestFixture.CreateAsync(TenantDefaults.DefaultTenantId);
        var sale = CreateSale("POS", DianPaymentCatalog.Efectivo, includeHealthyTaxes: false);

        var first = await fixture.Service.CreateFromSaleAsync(sale);
        var second = await fixture.Service.CreateFromSaleAsync(sale);
        var count = await fixture.Context.DocumentosElectronicos.CountAsync();

        Assert.Multiple(() =>
        {
            Assert.That(second.Id, Is.EqualTo(first.Id));
            Assert.That(count, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task CreateFromSale_DoesNotLeakDocumentsAcrossTenants()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var tenantA = await TestFixture.CreateAsync(TenantDefaults.DefaultTenantId, options);
        var sale = CreateSale("POS", DianPaymentCatalog.Efectivo, includeHealthyTaxes: false);
        await tenantA.Service.CreateFromSaleAsync(sale);

        var tenantBContext = new TenantContext();
        tenantBContext.Set("8007654321", "001");
        await using var tenantBDb = new ApplicationDbContext(options, tenantBContext);
        var visibleToB = await tenantBDb.DocumentosElectronicos.CountAsync();
        var leaked = await tenantBDb.DocumentosElectronicos.IgnoreQueryFilters()
            .CountAsync(d => d.TenantId == TenantDefaults.DefaultTenantId);

        Assert.Multiple(() =>
        {
            Assert.That(visibleToB, Is.EqualTo(0));
            Assert.That(leaked, Is.EqualTo(1));
        });
    }

    private static SaleCompleted CreateSale(string documentType, string paymentMeansCode, bool includeHealthyTaxes)
    {
        var taxes = new List<SaleItemTax>
        {
            new(DianTaxCodes.Iva, DianTaxCodes.IvaNombre, 19m, 1000m, 190m)
        };

        if (includeHealthyTaxes)
        {
            taxes.Add(new SaleItemTax(DianTaxCodes.Inc, DianTaxCodes.IncNombre, 8m, 1000m, 80m));
            taxes.Add(new SaleItemTax(DianTaxCodes.Ibua, DianTaxCodes.IbuaNombre, 10m, 1000m, 100m));
            taxes.Add(new SaleItemTax(DianTaxCodes.Icui, DianTaxCodes.IcuiNombre, 15m, 1000m, 150m));
        }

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
                    TotalTaxes = taxes.Sum(t => t.Amount),
                    LineTotal = 1000m + taxes.Sum(t => t.Amount),
                    Taxes = taxes
                }
            ])
        {
            TenantId = TenantDefaults.DefaultTenantId,
            SucursalId = "001",
            RequestedDocumentType = documentType,
            Customer = SaleCustomer.ConsumidorFinal(),
            Payment = new SalePayment("1", "tarjeta_debito", paymentMeansCode, "Tarjeta Débito"),
            Totals = new SaleTotals(1000m, 0m, taxes.Sum(t => t.Amount) + 73m, 1000m + taxes.Sum(t => t.Amount) + 73m),
            PlasticBagCount = 1,
            PlasticBagRate = 73m,
            PlasticBagTaxAmount = 73m,
            SoldAt = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-5))
        };
    }

    private sealed class TestFixture
    {
        public required ApplicationDbContext Context { get; init; }
        public required SaleCompletedDocumentService Service { get; init; }

        public static async Task<TestFixture> CreateAsync(
            string tenantId,
            DbContextOptions<ApplicationDbContext>? options = null,
            bool seed = true)
        {
            var tenantContext = new TenantContext();
            tenantContext.Set(tenantId, "001");
            options ??= new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options, tenantContext);
            if (seed)
            {
                await SeedTenantAsync(context, tenantId);
            }

            var service = new SaleCompletedDocumentService(
                new DocumentoElectronicoRepository(context),
                new EmisorRepository(context),
                new ClienteRepository(context),
                new NumeracionDocumentoRepository(context),
                new UnitOfWork(context),
                tenantContext);

            return new TestFixture { Context = context, Service = service };
        }

        private static async Task SeedTenantAsync(ApplicationDbContext context, string tenantId)
        {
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
