using FacturacionElectronica.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace FacturacionElectronica.API
{
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext(string[] args)
        {
            // Configuración para tiempo de diseño (migraciones)
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json")
                .AddJsonFile($"appsettings.Development.json", optional: true)
                .Build();

            var builder = new DbContextOptionsBuilder<ApplicationDbContext>();
            var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                ?? configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                connectionString = "Data Source=localhost,14331;Initial Catalog=FacturacionElectronica;Encrypt=True;TrustServerCertificate=True";
            }

            builder.UseSqlServer(connectionString, options =>
            {
                options.MigrationsAssembly(typeof(DesignTimeDbContextFactory).Assembly.FullName);
            });

            return new ApplicationDbContext(builder.Options);
        }
    }
}