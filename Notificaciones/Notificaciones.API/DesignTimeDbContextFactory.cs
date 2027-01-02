using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Notificaciones.Infrastructure.Data;

namespace Notificaciones.API;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<NotificacionesDbContext>
{
    public NotificacionesDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<NotificacionesDbContext>()
            .UseSqlServer(
                "Data Source=localhost,14331;Initial Catalog=Notificaciones;Encrypt=True;TrustServerCertificate=True",
                sql => sql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.FullName))
            .Options;
        return new NotificacionesDbContext(options);
    }
}
