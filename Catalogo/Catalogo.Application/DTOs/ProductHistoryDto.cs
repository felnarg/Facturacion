namespace Catalogo.Application.DTOs;

public sealed record ProductHistoryDto(
    Guid Id,
    Guid ProductId,
    string Action,
    string ChangedBy,
    DateTime ChangedAtUtc,
    IReadOnlyList<ProductFieldChangeDto> Changes);
