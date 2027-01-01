using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Usuarios.Application.Abstractions;
using Usuarios.Application.Services;
using Usuarios.Application.Validators;

namespace Usuarios.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Servicios de usuarios
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IAuthService, AuthService>();
        
        // Servicios RBAC
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IPermissionService, PermissionService>();

        services.AddScoped<ISupportTicketService, SupportTicketService>();
        services.AddValidatorsFromAssemblyContaining<CreateSupportTicketRequestValidator>();
        
        return services;
    }
}

