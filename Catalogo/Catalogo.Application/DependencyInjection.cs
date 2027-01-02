using Catalogo.Application.Abstractions;
using Catalogo.Application.DTOs;
using Catalogo.Application.Services;
using Catalogo.Application.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Catalogo.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICurrentUserAccessor, SystemCurrentUserAccessor>();
        services.AddScoped<IValidator<CreateProductRequest>, CreateProductRequestValidator>();
        services.AddScoped<IValidator<UpdateProductRequest>, UpdateProductRequestValidator>();
        return services;
    }
}
