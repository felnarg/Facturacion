using Compras.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Compras.API;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ComprasDbContext>
{
    public ComprasDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ComprasDbContext>()
            .UseSqlServer(
                "Data Source=localhost,14331;Initial Catalog=Compras;Encrypt=True;TrustServerCertificate=True",
                sql => sql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.FullName))
            .Options;
        return new ComprasDbContext(options);
    }
}
