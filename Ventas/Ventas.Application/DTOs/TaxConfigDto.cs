namespace Ventas.Application.DTOs;

public sealed record TaxConfigDto(
    decimal IncbRate,
    decimal UvtValue,
    decimal IbuaLowRatePer100Ml,
    decimal IbuaHighRatePer100Ml,
    bool IssuerIsIvaResponsible = true);
