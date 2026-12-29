using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Ventas.Application.Abstractions;
using Ventas.Application.Services;
using Ventas.Application.Validation;

namespace Ventas.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ISaleService, SaleService>();
        services.AddScoped<IValidator<DTOs.CreateSaleRequest>, CreateSaleRequestValidator>();
        return services;
    }
}
