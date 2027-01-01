namespace Inventario.Application.DTOs;

public sealed record StockMovementDto(
    Guid Id,
    Guid ProductId,
    string MovementType,
    string ReferenceType,
    Guid? ReferenceId,
    int QuantityDelta,
    decimal UnitCost,
    int BalanceAfter,
    string Notes,
    DateTime CreatedAtUtc);
