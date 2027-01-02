using Compras.Domain.Entities;
using Facturacion.Shared.Tenant;

namespace Compras.Infrastructure.Data.Seed;

public static class SeedSuppliers
{
    public static IReadOnlyList<object> Get()
    {
        var createdAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        return new List<object>
        {
            new
            {
                Id = Guid.Parse("7b91c222-62cb-4e1b-8c1b-0f3cf01a1a11"),
                TenantId = TenantDefaults.DefaultTenantId,
                Name = "Distribuidora Central",
                ContactName = "Maria Lopez",
                Phone = "+57 300 111 2233",
                Email = "maria@distribuidoracentral.com",
                Address = "Calle 10 # 15-20",
                TaxId = "900111222",
                CreatedAt = createdAt
            },
            new
            {
                Id = Guid.Parse("e12f64b9-0b0b-4f7f-9b2b-9e9d4d2a2a22"),
                TenantId = TenantDefaults.DefaultTenantId,
                Name = "Proveedores del Norte",
                ContactName = "Juan Perez",
                Phone = "+57 300 222 3344",
                Email = "juan@proveedoresnorte.com",
                Address = "Carrera 45 # 22-10",
                TaxId = "900333444",
                CreatedAt = createdAt
            },
            new
            {
                Id = Guid.Parse("3b99c56f-9a9a-4f2f-8c4c-8f31b3c3c333"),
                TenantId = TenantDefaults.DefaultTenantId,
                Name = "Alimentos Premium",
                ContactName = "Luisa Gomez",
                Phone = "+57 300 333 4455",
                Email = "luisa@alimentos-premium.com",
                Address = "Av. 80 # 40-30",
                TaxId = "900555666",
                CreatedAt = createdAt
            }
        };
    }
}
