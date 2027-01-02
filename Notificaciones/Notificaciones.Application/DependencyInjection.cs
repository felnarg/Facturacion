using Microsoft.Extensions.DependencyInjection;
using Notificaciones.Application.Abstractions;
using Notificaciones.Application.EventHandlers;
using Notificaciones.Application.Services;

namespace Notificaciones.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IInternalNotificationService, InternalNotificationService>();
        services.AddScoped<NegativeStockDetectedHandler>();
        services.AddScoped<FacturaTransmitidaDianHandler>();
        return services;
    }
}
