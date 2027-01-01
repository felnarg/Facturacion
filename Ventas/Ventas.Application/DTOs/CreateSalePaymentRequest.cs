namespace Ventas.Application.DTOs;

public sealed record CreateSalePaymentRequest(
    string Method,
    decimal Amount);
