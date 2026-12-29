namespace Ventas.Application.DTOs;

public sealed record CreateSaleRequest(
    IReadOnlyList<CreateSaleItemRequest> Items,
    string? PaymentMethod,
    decimal? TotalAmount,
    string? CustomerIdentificationType,
    string? CustomerIdentification,
    Guid? ClienteId = null,
    string? CustomerName = null,
    string? CustomerEmail = null,
    string? RequestedDocumentType = "POS",
    string? PaymentForm = null,
    string? PaymentMeans = null,
    string? SaleType = "detal",
    int PlasticBagCount = 0);
