namespace Ventas.Application.DTOs;

public sealed record SaleItemTaxDto(
    string Code,
    string Name,
    decimal Rate,
    decimal BaseAmount,
    decimal Amount);
