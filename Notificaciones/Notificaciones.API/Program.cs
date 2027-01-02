using Facturacion.Shared.Security;
using Microsoft.EntityFrameworkCore;
using Notificaciones.API.Workers;
using Notificaciones.Application;
using Notificaciones.Domain.Interfaces;
using Notificaciones.Infrastructure.Data;
using Notificaciones.Infrastructure.Email;
using Notificaciones.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

RequiredSecrets.ValidateApi(builder.Configuration, builder.Environment);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Notificaciones API", Version = "v1" });
});

builder.Services.AddFacturacionTenantContext();
builder.Services.AddFacturacionJwtAuthentication(builder.Configuration);

builder.Services.AddDbContext<NotificacionesDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.MigrationsAssembly(typeof(Program).Assembly.FullName)));

builder.Services.AddScoped<INotificacionRepository, NotificacionRepository>();
builder.Services.AddScoped<IInternalNotificationRepository, InternalNotificationRepository>();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddApplication();
builder.Services.AddHostedService<EventConsumerWorker>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:3000", "http://127.0.0.1:3000"];

builder.Services.AddCors(opts =>
    opts.AddPolicy("frontend", p => p.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("frontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseFacturacionTenantContext();
app.MapControllers();

try
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<NotificacionesDbContext>();
    var logger  = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    logger.LogInformation("[Notificaciones] Aplicando migraciones...");
    await context.Database.MigrateAsync();
    logger.LogInformation("[Notificaciones] Migraciones aplicadas OK.");
}
catch (Exception ex)
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogError(ex, "[Notificaciones] Error aplicando migraciones.");
    if (app.Environment.IsProduction()) throw;
}

app.Run();

public partial class Program;
