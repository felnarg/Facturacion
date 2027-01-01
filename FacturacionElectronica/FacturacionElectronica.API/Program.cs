using Facturacion.Shared.Crypto;
using Facturacion.Shared.Security;
using Facturacion.Shared.Serialization;
using Facturacion.Shared.Tenant;
using FacturacionElectronica.Application.Services;
using FacturacionElectronica.Domain.Interfaces;
using FacturacionElectronica.Infrastructure.Data;
using FacturacionElectronica.Infrastructure.EventBus;
using FacturacionElectronica.Infrastructure.Repositories;
using FacturacionElectronica.Infrastructure.Services;
using FluentValidation;
using FluentValidation.AspNetCore;
using FacturacionElectronica.Application.Validation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

RequiredSecrets.ValidateApi(builder.Configuration, builder.Environment, requireCertificateEncryption: true);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
        options.JsonSerializerOptions.Converters.Add(new UtcNullableDateTimeJsonConverter());
    });
builder.Services.AddValidatorsFromAssemblyContaining<IssueNoteRequestValidator>();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddFacturacionTenantContext();
builder.Services.AddFacturacionJwtAuthentication(builder.Configuration);
builder.Services.AddFacturacionCertificateProtection(builder.Configuration);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.MigrationsAssembly(typeof(Program).Assembly.FullName)));

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IDocumentoElectronicoRepository, DocumentoElectronicoRepository>();
builder.Services.AddScoped<IEmisorRepository, EmisorRepository>();
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<INumeracionDocumentoRepository, NumeracionDocumentoRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ISaleCompletedDocumentService, SaleCompletedDocumentService>();
builder.Services.AddScoped<IDocumentEmissionService, DocumentEmissionService>();
builder.Services.AddHostedService<SaleCompletedConsumer>();
builder.Services.AddHostedService<FacturacionElectronica.Infrastructure.Workers.ContingencyRetryWorker>();

builder.Services.AddScoped<IXmlGeneratorService, XmlGeneratorService>();
builder.Services.AddScoped<IFirmaDigitalService, FirmaDigitalService>();
builder.Services.AddScoped<IDianSoapService, DianSoapService>();
builder.Services.AddScoped<ICertificateMaterializer, CertificateMaterializer>();
builder.Services.AddScoped<IPdfGeneratorService, PdfGeneratorService>();
builder.Services.AddScoped<IAttachedDocumentService, AttachedDocumentService>();
builder.Services.AddScoped<FacturacionElectronica.Application.Abstractions.IIntegrationEventPublisher, IntegrationEventPublisher>();

builder.Services.AddHttpClient("DianSoap", client =>
{
    var timeout = builder.Configuration.GetValue<int>("Dian:TimeoutSegundos", 120);
    client.Timeout = TimeSpan.FromSeconds(timeout);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
});

// Publisher-only: SaleCompletedConsumer es el único consumidor de facturacion.electronica.events.
builder.Services.AddSingleton<IEventBus>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var tenantContext = sp.GetRequiredService<ITenantContext>();
    var password = config["RabbitMQ:Password"];
    var userName = config["RabbitMQ:UserName"];
    if (password is not { Length: > 0 } || userName is not { Length: > 0 })
    {
        throw new InvalidOperationException("RabbitMQ:UserName y RabbitMQ:Password son obligatorios.");
    }

    return new RabbitMQEventBus(
        hostName:     config["RabbitMQ:HostName"]  ?? "rabbitmq",
        userName:     userName,
        password:     password,
        exchangeName: config["RabbitMQ:Exchange"]  ?? "facturacion.events",
        queueName:    config["RabbitMQ:Queue"]     ?? SaleCompletedConsumer.EventsQueueName,
        tenantContext: tenantContext
    );
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:3000", "http://127.0.0.1:3000"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (builder.Configuration["ASPNETCORE_HTTPS_PORT"] != null
    || builder.Configuration["Kestrel:Endpoints:Https:Url"] != null)
    app.UseHttpsRedirection();

app.UseCors("frontend");
app.UseAuthentication();
app.UseAuthorization();
app.UseFacturacionTenantContext();
app.MapControllers();

try
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;

    var context = services.GetRequiredService<ApplicationDbContext>();
    var protector = services.GetRequiredService<ISecretProtector>();
    var logger = services.GetRequiredService<ILogger<Program>>();

    logger.LogInformation("=== INICIANDO MIGRACIONES Y SEED ===");
    await context.Database.MigrateAsync();

    logger.LogInformation("=== INICIANDO SEED DE DATOS ===");
    await SeedData.Initialize(context, protector, logger);
    logger.LogInformation("=== SEED COMPLETADO ===");
}
catch (Exception ex)
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogError(ex, "ERROR CRÍTICO: An error occurred while migrating or seeding the database.");
    if (app.Environment.IsProduction())
    {
        throw;
    }
}

app.Run();

public partial class Program;
