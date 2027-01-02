using Compras.Application.Abstractions;
using Compras.Application.DTOs;
using Compras.Application.Services;
using Compras.Application.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Compras.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IPurchaseService, PurchaseService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IValidator<CreateSupplierRequest>, CreateSupplierRequestValidator>();
        services.AddScoped<IValidator<UpdateSupplierRequest>, UpdateSupplierRequestValidator>();
        services.AddScoped<IValidator<CreatePurchaseRequest>, CreatePurchaseRequestValidator>();
        return services;
    }
}
