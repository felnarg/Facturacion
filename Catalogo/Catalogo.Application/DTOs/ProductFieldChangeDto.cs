namespace Catalogo.Application.DTOs;

public sealed record ProductFieldChangeDto(
    string Field,
    string OldValue,
    string NewValue);
