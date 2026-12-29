using System.Text.Json.Serialization;
using Clientes.Application;
using Clientes.Infrastructure;
using Clientes.Infrastructure.Data.Seed;
using Facturacion.Shared.Security;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

RequiredSecrets.ValidateApi(builder.Configuration, builder.Environment);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddFacturacionTenantContext();
builder.Services.AddFacturacionJwtAuthentication(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddFluentValidationClientsideAdapters();
builder.Services.AddValidatorsFromAssembly(typeof(Clientes.Application.DependencyInjection).Assembly);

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
    var dbContext = scope.ServiceProvider.GetRequiredService<Clientes.Infrastructure.Data.ClientesDbContext>();
    dbContext.Database.Migrate();
    await SeedCustomers.SeedAsync(dbContext);
}

app.Run();

public partial class Program;
