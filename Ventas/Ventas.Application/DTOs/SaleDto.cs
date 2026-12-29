namespace Ventas.Application.DTOs;

public sealed record SaleDto(
    Guid Id,
    DateTime CreatedAt,
    DateTimeOffset SoldAt,
    Guid? ClienteId,
    string CustomerIdentificationType,
    string CustomerIdentification,
    string CustomerName,
    string CustomerEmail,
    string RequestedDocumentType,
    string PaymentForm,
    string PaymentMeans,
    string PaymentMeansCode,
    string SaleType,
    int PlasticBagCount,
    decimal PlasticBagRate,
    decimal PlasticBagTaxAmount,
    decimal Subtotal,
    decimal TotalDiscount,
    decimal TotalTaxes,
    decimal GrandTotal,
    IReadOnlyList<SaleItemDto> Items);
