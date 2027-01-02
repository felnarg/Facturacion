using Facturacion.Shared.Events;
using Facturacion.Shared.Tenant;
using Microsoft.EntityFrameworkCore;
using Notificaciones.Application.Services;
using Notificaciones.Domain.Entities;
using Notificaciones.Infrastructure.Data;
using Notificaciones.Infrastructure.Repositories;
using NUnit.Framework;

namespace Facturacion.Notificaciones.Tests;

[TestFixture]
public sealed class InternalNotificationTests
{
    [Test]
    public async Task NegativeStock_CreatesAdminWarningIsolatedByTenantAndRole()
    {
        var options = new DbContextOptionsBuilder<NotificacionesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var tenantA = new TenantContext();
        tenantA.Set(TenantDefaults.DefaultTenantId, "001");
        await using var contextA = new NotificacionesDbContext(options, tenantA);
        var serviceA = new InternalNotificationService(new InternalNotificationRepository(contextA), tenantA);
        var saleId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var cashierId = Guid.NewGuid();

        await serviceA.CreateNegativeStockWarningAsync(new NegativeStockDetected(
            saleId,
            productId,
            "Arroz",
            "1001",
            1,
            3,
            -2)
        {
            TenantId = TenantDefaults.DefaultTenantId,
            SucursalId = "001"
        });

        var adminList = await serviceA.ListForCurrentUserAsync(adminId, ["store_manager"]);
        var cashierList = await serviceA.ListForCurrentUserAsync(cashierId, ["cashier"]);
        var marked = await serviceA.MarkAsReadAsync(adminList.Notifications[0].InternalNotificationId, adminId, ["store_manager"]);
        var afterRead = await serviceA.CountUnreadAsync(adminId, ["store_manager"]);

        var tenantB = new TenantContext();
        tenantB.Set("8007654321", "001");
        await using var contextB = new NotificacionesDbContext(options, tenantB);
        var serviceB = new InternalNotificationService(new InternalNotificationRepository(contextB), tenantB);
        var leaked = await serviceB.ListForCurrentUserAsync(adminId, ["superadmin"]);

        Assert.Multiple(() =>
        {
            Assert.That(adminList.Notifications, Has.Count.EqualTo(1));
            Assert.That(adminList.UnreadCount, Is.EqualTo(1));
            Assert.That(adminList.Notifications[0].ProductName, Is.EqualTo("Arroz"));
            Assert.That(adminList.Notifications[0].ResultingStock, Is.EqualTo(-2));
            Assert.That(adminList.Notifications[0].SaleId, Is.EqualTo(saleId));
            Assert.That(cashierList.Notifications, Is.Empty);
            Assert.That(marked, Is.True);
            Assert.That(afterRead, Is.EqualTo(0));
            Assert.That(leaked.Notifications, Is.Empty);
            Assert.That(InternalNotificationRoles.IsAdministrator(["cashier"]), Is.False);
        });
    }
}
