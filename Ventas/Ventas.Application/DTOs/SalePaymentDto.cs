namespace Ventas.Application.DTOs;

public sealed record SalePaymentDto(
    string Method,
    decimal Amount,
    string PaymentMeansCode);
