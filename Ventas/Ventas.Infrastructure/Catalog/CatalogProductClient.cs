using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Ventas.Application.Abstractions;

namespace Ventas.Infrastructure.Catalog;

public sealed class CatalogOptions
{
    public const string SectionName = "Catalogo";
    public string BaseUrl { get; set; } = "http://localhost:5008";
}

public sealed class CatalogProductClient : ICatalogProductClient
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CatalogProductClient(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<CatalogProductSnapshot?> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/products/{productId}");
        var authorization = _httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (authorization is { Length: > 0 })
        {
            request.Headers.Authorization = AuthenticationHeaderValue.Parse(authorization);
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var product = await response.Content.ReadFromJsonAsync<CatalogProductResponse>(cancellationToken);
        if (product is not { Id: var id } || id == Guid.Empty)
        {
            return null;
        }

        return new CatalogProductSnapshot(
            product.Id,
            product.Name,
            product.InternalProductCode,
            product.Price,
            product.SalePercentage,
            product.WholesaleSalePercentage,
            product.SpecialSalePercentage,
            product.Iva,
            product.ConsumptionTaxPercentage,
            product.IbuaPercentage,
            product.IcuiPercentage,
            product.VolumeMl,
            product.SugarGramsPer100Ml,
            product.Barcode ?? string.Empty,
            product.IsIncbExempt);
    }

    private sealed record CatalogProductResponse(
        Guid Id,
        string Name,
        int InternalProductCode,
        decimal Price,
        decimal SalePercentage,
        decimal WholesaleSalePercentage,
        decimal SpecialSalePercentage,
        decimal Iva,
        decimal ConsumptionTaxPercentage,
        decimal IbuaPercentage,
        decimal IcuiPercentage,
        decimal VolumeMl = 0m,
        decimal SugarGramsPer100Ml = 0m,
        string? Barcode = null,
        bool IsIncbExempt = false);
}
