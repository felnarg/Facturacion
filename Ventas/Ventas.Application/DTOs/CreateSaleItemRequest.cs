namespace Ventas.Application.DTOs;

public sealed record CreateSaleItemRequest(
    Guid ProductId,
    int Quantity,
    decimal Discount = 0m,
    bool IsPackagingBag = false);
