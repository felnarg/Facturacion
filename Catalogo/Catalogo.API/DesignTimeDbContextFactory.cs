using Catalogo.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Catalogo.API;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CatalogoDbContext>
{
    public CatalogoDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CatalogoDbContext>()
            .UseSqlServer(
                "Data Source=localhost,14331;Initial Catalog=Catalogo;Encrypt=True;TrustServerCertificate=True",
                sql => sql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.FullName))
            .Options;
        return new CatalogoDbContext(options);
    }
}
