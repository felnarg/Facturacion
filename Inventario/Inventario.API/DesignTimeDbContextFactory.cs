using Inventario.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Inventario.API;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<InventarioDbContext>
{
    public InventarioDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<InventarioDbContext>()
            .UseSqlServer(
                "Data Source=localhost,14331;Initial Catalog=Inventario;Encrypt=True;TrustServerCertificate=True",
                sql => sql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.FullName))
            .Options;
        return new InventarioDbContext(options);
    }
}
