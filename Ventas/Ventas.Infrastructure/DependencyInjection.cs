using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Ventas.Application.Abstractions;
using Ventas.Application.Options;
using Ventas.Domain.Repositories;
using Ventas.Infrastructure.Catalog;
using Ventas.Infrastructure.Data;
using Ventas.Infrastructure.Messaging;
using Ventas.Infrastructure.Repositories;

namespace Ventas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<VentasDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions => sqlOptions.MigrationsAssembly("Ventas.API")));

        services.AddScoped<ISaleRepository, SaleRepository>();

        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMQ"));
        services.AddSingleton<IEventBus, RabbitMqEventBus>();

        services.Configure<TaxOptions>(configuration.GetSection(TaxOptions.SectionName));
        services.Configure<CatalogOptions>(configuration.GetSection(CatalogOptions.SectionName));
        services.AddHttpContextAccessor();
        services.AddHttpClient<ICatalogProductClient, CatalogProductClient>((provider, client) =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<CatalogOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
        });

        return services;
    }
}
