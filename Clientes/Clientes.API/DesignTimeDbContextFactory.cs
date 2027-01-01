using Clientes.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Clientes.API;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ClientesDbContext>
{
    public ClientesDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ClientesDbContext>()
            .UseSqlServer(
                "Data Source=localhost,14331;Initial Catalog=Clientes;Encrypt=True;TrustServerCertificate=True",
                sql => sql.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.FullName))
            .Options;
        return new ClientesDbContext(options);
    }
}
