namespace Facturacion.Shared.Events;

public record NegativeStockDetected(
    Guid SaleId,
    Guid ProductId,
    string ProductName,
    string ProductCode,
    int PreviousStock,
    int SoldQuantity,
    int ResultingStock)
    : IntegrationEvent(Guid.NewGuid(), DateTime.UtcNow);
