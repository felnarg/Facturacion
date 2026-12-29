namespace Facturacion.Shared.Events;

public record IntegrationEvent(Guid Id, DateTime OccurredOn)
{
    public string TenantId { get; init; } = string.Empty;
    public string? SucursalId { get; init; }
}
