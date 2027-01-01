namespace Ventas.Application.DTOs;

public sealed record SaleItemTaxDto(
    string Code,
    string Name,
    decimal Rate,
    decimal BaseAmount,
    decimal Amount,
    decimal PerUnitAmount = 0m,
    decimal BaseUnitMeasure = 0m,
    string? UnitCode = null);
