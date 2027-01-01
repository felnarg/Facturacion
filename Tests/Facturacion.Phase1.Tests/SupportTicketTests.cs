using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Usuarios.Application.DTOs;
using Usuarios.Application.Services;
using Usuarios.Application.Validators;
using Usuarios.Domain.Constants;
using Usuarios.Domain.Entities;
using Usuarios.Infrastructure.Data;
using Usuarios.Infrastructure.Repositories;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class SupportTicketTests
{
    private const string TenantA = "901632266";
    private const string TenantB = "8007654321";

    [Test]
    public async Task Create_RejectsEmptyOrTooShortDescription()
    {
        var harness = CreateHarness(TenantA);
        var actor = CreateActor();

        var empty = Assert.ThrowsAsync<ArgumentException>(() =>
            harness.Service.CreateAsync(new CreateSupportTicketRequest("   ", "/ventas"), actor));
        var tooShort = Assert.ThrowsAsync<ArgumentException>(() =>
            harness.Service.CreateAsync(new CreateSupportTicketRequest("hola", "/ventas"), actor));

        var stored = await harness.Db.SupportTickets.CountAsync();

        Assert.Multiple(() =>
        {
            Assert.That(empty, Is.Not.Null);
            Assert.That(tooShort, Is.Not.Null);
            Assert.That(stored, Is.EqualTo(0));
        });
    }

    [Test]
    public async Task Create_PersistsTenantFromContextAndOpensTicket()
    {
        var harness = CreateHarness(TenantA);
        var actor = CreateActor();

        var created = await harness.Service.CreateAsync(
            new CreateSupportTicketRequest("  La tirilla no muestra la hora local.  ", "/documentos"),
            actor);

        var persisted = await harness.Db.SupportTickets.SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(created.TicketNumber, Is.EqualTo("TK-0001"));
            Assert.That(created.Status, Is.EqualTo(SupportTicketStatuses.Abierto));
            Assert.That(created.Description, Is.EqualTo("La tirilla no muestra la hora local."));
            Assert.That(created.Route, Is.EqualTo("/documentos"));
            Assert.That(created.CreatedAtUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(persisted.TenantId, Is.EqualTo(TenantA));
            Assert.That(persisted.UserId, Is.EqualTo(actor.UserId));
            Assert.That(persisted.UserEmail, Is.EqualTo(actor.Email));
            Assert.That(persisted.UserName, Is.EqualTo(actor.Name));
            Assert.That(persisted.Status, Is.EqualTo(SupportTicketStatuses.Abierto));
            Assert.That(persisted.Description, Is.Not.Null.And.Not.Empty);
            Assert.That(persisted.TicketNumber, Is.Not.Null.And.Not.Empty);
            Assert.That(persisted.Route, Is.Not.Null.And.Not.Empty);
            Assert.That(persisted.ResolvedAtUtc, Is.Null);
        });
    }

    [Test]
    public async Task TenantA_CannotReadOrUpdateTenantBTickets()
    {
        var databaseName = Guid.NewGuid().ToString();
        var tenantContext = new TenantContext();
        var options = CreateOptions(databaseName);

        tenantContext.Set(TenantB, "001");
        Guid foreignTicketId;
        await using (var seedDb = new UsuariosDbContext(options, tenantContext))
        {
            var seed = CreateService(seedDb, tenantContext);
            var created = await seed.CreateAsync(
                new CreateSupportTicketRequest("Error en caja del tenant B", "/ventas"),
                CreateActor("cajero-b@zupply.com"));
            foreignTicketId = created.Id;
        }

        tenantContext.Set(TenantA, "001");
        await using var tenantADb = new UsuariosDbContext(options, tenantContext);
        var tenantA = CreateService(tenantADb, tenantContext);
        var adminA = CreateActor("admin-a@zupply.com", canReviewAll: true);

        var visible = await tenantA.ListAsync(adminA, status: null);
        var leaked = await tenantADb.SupportTickets.IgnoreQueryFilters()
            .Where(ticket => ticket.TenantId == TenantB)
            .ToListAsync();
        var update = Assert.ThrowsAsync<InvalidOperationException>(() =>
            tenantA.UpdateAsync(
                foreignTicketId,
                new UpdateSupportTicketRequest(SupportTicketStatuses.EnRevision, "Intento cruzado"),
                adminA));

        Assert.Multiple(() =>
        {
            Assert.That(visible, Is.Empty);
            Assert.That(leaked, Has.Count.EqualTo(1));
            Assert.That(update, Is.Not.Null);
            Assert.That(update!.Message, Does.Contain("no encontrado"));
        });
    }

    [Test]
    public async Task UpdateStatus_FromAbiertoToEnRevisionToResuelto_SetsResolvedAtAndNotes()
    {
        var harness = CreateHarness(TenantA);
        var reporter = CreateActor();
        var admin = CreateActor("admin@zupply.com", canReviewAll: true);

        var created = await harness.Service.CreateAsync(
            new CreateSupportTicketRequest("El botón de cobro no responde en caja.", "/ventas"),
            reporter);

        var inReview = await harness.Service.UpdateAsync(
            created.Id,
            new UpdateSupportTicketRequest(SupportTicketStatuses.EnRevision, "Revisando logs de POS"),
            admin);

        var resolved = await harness.Service.UpdateAsync(
            created.Id,
            new UpdateSupportTicketRequest(SupportTicketStatuses.Resuelto, "Se corrigió el timeout del cobro."),
            admin);

        var persisted = await harness.Db.SupportTickets.SingleAsync(ticket => ticket.Id == created.Id);

        Assert.Multiple(() =>
        {
            Assert.That(inReview.Status, Is.EqualTo(SupportTicketStatuses.EnRevision));
            Assert.That(inReview.ResolutionNotes, Is.EqualTo("Revisando logs de POS"));
            Assert.That(inReview.ResolvedAtUtc, Is.Null);
            Assert.That(resolved.Status, Is.EqualTo(SupportTicketStatuses.Resuelto));
            Assert.That(resolved.ResolutionNotes, Is.EqualTo("Se corrigió el timeout del cobro."));
            Assert.That(resolved.ResolvedAtUtc, Is.Not.Null);
            Assert.That(resolved.ResolvedAtUtc!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(persisted.Status, Is.EqualTo(SupportTicketStatuses.Resuelto));
            Assert.That(persisted.ResolutionNotes, Is.EqualTo("Se corrigió el timeout del cobro."));
            Assert.That(persisted.ResolvedAtUtc, Is.Not.Null);
            Assert.That(persisted.TenantId, Is.EqualTo(TenantA));
        });
    }

    private static TicketHarness CreateHarness(string tenantId)
    {
        var tenantContext = new TenantContext();
        tenantContext.Set(tenantId, "001");
        var db = new UsuariosDbContext(CreateOptions(Guid.NewGuid().ToString()), tenantContext);
        return new TicketHarness(db, CreateService(db, tenantContext));
    }

    private static SupportTicketService CreateService(UsuariosDbContext db, ITenantContext tenantContext)
    {
        return new SupportTicketService(
            new SupportTicketRepository(db),
            tenantContext,
            new CreateSupportTicketRequestValidator(),
            new UpdateSupportTicketRequestValidator());
    }

    private static DbContextOptions<UsuariosDbContext> CreateOptions(string databaseName)
    {
        return new DbContextOptionsBuilder<UsuariosDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
    }

    private static SupportTicketActor CreateActor(
        string email = "cajero@zupply.com",
        bool canReviewAll = false)
    {
        return new SupportTicketActor(Guid.NewGuid(), email, "Cajero Demo", canReviewAll);
    }

    private sealed record TicketHarness(UsuariosDbContext Db, SupportTicketService Service);
}
