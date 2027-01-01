using Facturacion.Shared.Dian;

namespace Facturacion.Shared.Events;

public record SaleCompleted(Guid SaleId, IReadOnlyList<SaleItem> Items)
    : IntegrationEvent(Guid.NewGuid(), DateTime.UtcNow)
{
    public DateTimeOffset SoldAt { get; init; }
    public string RequestedDocumentType { get; init; } = "FEV";
    public SaleCustomer Customer { get; init; } = SaleCustomer.ConsumidorFinal();
    public SalePayment Payment { get; init; } = SalePayment.Cash();
    public IReadOnlyList<SalePaymentSplit> Payments { get; init; } = [];
    public SaleTotals Totals { get; init; } = new(0, 0, 0, 0);
    public int PlasticBagCount { get; init; }
    public decimal PlasticBagTaxAmount { get; init; }
    public decimal PlasticBagRate { get; init; }
}

public record SaleItem(Guid ProductId, int Quantity)
{
    public string ProductCode { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public decimal Discount { get; init; }
    public decimal Subtotal { get; init; }
    public decimal TotalTaxes { get; init; }
    public decimal LineTotal { get; init; }
    public decimal VolumeMl { get; init; }
    public decimal SugarGramsPer100Ml { get; init; }
    public IReadOnlyList<SaleItemTax> Taxes { get; init; } = [];
}

public record SaleItemTax(
    string Code,
    string Name,
    decimal Rate,
    decimal BaseAmount,
    decimal Amount)
{
    public decimal PerUnitAmount { get; init; }
    public decimal BaseUnitMeasure { get; init; }
    public string? UnitCode { get; init; }
}

public record SaleCustomer(
    Guid? ClienteId,
    string IdentificationType,
    string IdentificationNumber,
    string Name,
    string Email)
{
    public static SaleCustomer ConsumidorFinal() => new(
        null,
        Facturacion.Shared.Dian.ConsumidorFinal.IdentificationType,
        Facturacion.Shared.Dian.ConsumidorFinal.IdentificationNumber,
        Facturacion.Shared.Dian.ConsumidorFinal.Name,
        Facturacion.Shared.Dian.ConsumidorFinal.Email);
}

public record SalePayment(
    string PaymentForm,
    string PaymentMeans,
    string PaymentMeansCode,
    string PaymentMeansName)
{
    public static SalePayment Cash() => new(
        DianPaymentCatalog.Contado,
        "efectivo",
        DianPaymentCatalog.Efectivo,
        "Efectivo");
}

public record SalePaymentSplit(
    string PaymentForm,
    string PaymentMeans,
    string PaymentMeansCode,
    string PaymentMeansName,
    decimal Amount);

public record SaleTotals(
    decimal Subtotal,
    decimal TotalDiscount,
    decimal TotalTaxes,
    decimal GrandTotal);
