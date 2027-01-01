using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Ventas.Infrastructure.Data;

namespace Ventas.API;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<VentasDbContext>
{
    public VentasDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseSqlServer(
                "Data Source=localhost,14331;Initial Catalog=Ventas;Encrypt=True;TrustServerCertificate=True",
                sql => sql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.FullName))
            .Options;
        return new VentasDbContext(options);
    }
}
