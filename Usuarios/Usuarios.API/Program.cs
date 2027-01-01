using Facturacion.Shared.Security;
using Facturacion.Shared.Serialization;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Usuarios.API.Auth;
using Usuarios.Application;
using Usuarios.Infrastructure;
using Usuarios.Infrastructure.Seeding;

var builder = WebApplication.CreateBuilder(args);

RequiredSecrets.ValidateApi(builder.Configuration, builder.Environment, requireRabbitMq: false);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
        options.JsonSerializerOptions.Converters.Add(new UtcNullableDateTimeJsonConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddFacturacionTenantContext();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddRbacSeeder();
builder.Services.AddFacturacionJwtAuthentication(builder.Configuration);
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssembly(typeof(Usuarios.Application.DependencyInjection).Assembly);

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseFacturacionTenantContext();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<Usuarios.Infrastructure.Data.UsuariosDbContext>();
    dbContext.Database.Migrate();

    var seeder = scope.ServiceProvider.GetRequiredService<RbacSeeder>();
    await seeder.SeedAsync();
}

app.Run();

public partial class Program;
