using Catalogo.API.Security;
using Catalogo.Application;
using Catalogo.Application.Abstractions;
using Catalogo.Infrastructure;
using Catalogo.Infrastructure.Data.Seed;
using Facturacion.Shared.Security;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

RequiredSecrets.ValidateApi(builder.Configuration, builder.Environment);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddFacturacionTenantContext();
builder.Services.AddFacturacionJwtAuthentication(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<ICurrentUserAccessor, HttpCurrentUserAccessor>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = string.Empty;
});

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseFacturacionTenantContext();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<Catalogo.Infrastructure.Data.CatalogoDbContext>();
    dbContext.Database.Migrate();
    await SeedPlasticBagProducts.SeedAsync(dbContext);
}

app.Run();

public partial class Program;
