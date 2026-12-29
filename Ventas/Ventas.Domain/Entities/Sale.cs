using Facturacion.Shared.Dian;
using Facturacion.Shared.Tenant;
using Facturacion.Shared.Time;

namespace Ventas.Domain.Entities;

public class Sale : ISucursalEntity
{
    private readonly List<SaleItem> _items = new();

    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string SucursalId { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTimeOffset SoldAt { get; private set; }
    public Guid? ClienteId { get; private set; }
    public string CustomerIdentificationType { get; private set; } = ConsumidorFinal.IdentificationType;
    public string CustomerIdentification { get; private set; } = ConsumidorFinal.IdentificationNumber;
    public string CustomerName { get; private set; } = ConsumidorFinal.Name;
    public string CustomerEmail { get; private set; } = ConsumidorFinal.Email;
    public string RequestedDocumentType { get; private set; } = "POS";
    public string PaymentForm { get; private set; } = DianPaymentCatalog.Contado;
    public string PaymentMeans { get; private set; } = "efectivo";
    public string PaymentMeansCode { get; private set; } = DianPaymentCatalog.Efectivo;
    public string SaleType { get; private set; } = "detal";
    public int PlasticBagCount { get; private set; }
    public decimal PlasticBagRate { get; private set; }
    public decimal PlasticBagTaxAmount { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal TotalDiscount { get; private set; }
    public decimal TotalTaxes { get; private set; }
    public decimal GrandTotal { get; private set; }
    public IReadOnlyCollection<SaleItem> Items => _items;

    private Sale()
    {
    }

    public Sale(
        IEnumerable<SaleItem> items,
        SaleCustomerInfo customer,
        string requestedDocumentType,
        string paymentForm,
        string paymentMeans,
        string paymentMeansCode,
        string saleType,
        int plasticBagCount,
        decimal plasticBagRate,
        decimal plasticBagTaxAmount,
        decimal subtotal,
        decimal totalDiscount,
        decimal totalTaxes,
        decimal grandTotal)
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
        SoldAt = ColombiaTime.Now();
        _items = items?.ToList() ?? throw new ArgumentNullException(nameof(items));
        if (_items.Count == 0)
        {
            throw new ArgumentException("La venta debe tener al menos un item.", nameof(items));
        }

        ApplyCustomer(customer, requestedDocumentType);
        RequestedDocumentType = NormalizeDocumentType(requestedDocumentType);
        PaymentForm = paymentForm;
        PaymentMeans = paymentMeans;
        PaymentMeansCode = paymentMeansCode;
        SaleType = string.IsNullOrWhiteSpace(saleType) ? "detal" : saleType.Trim().ToLowerInvariant();
        PlasticBagCount = plasticBagCount;
        PlasticBagRate = plasticBagRate;
        PlasticBagTaxAmount = plasticBagTaxAmount;
        Subtotal = subtotal;
        TotalDiscount = totalDiscount;
        TotalTaxes = totalTaxes;
        GrandTotal = grandTotal;
    }

    public void AssignTenant(string tenantId)
    {
        TenantId = tenantId;
    }

    public void AssignSucursal(string sucursalId)
    {
        SucursalId = sucursalId;
    }

    private void ApplyCustomer(SaleCustomerInfo customer, string requestedDocumentType)
    {
        if (customer is not { IdentificationNumber: { Length: > 0 }, Name: { Length: > 0 } })
        {
            customer = SaleCustomerInfo.ConsumidorFinal();
        }

        var documentType = NormalizeDocumentType(requestedDocumentType);
        if (documentType == "FEV" &&
            string.Equals(customer.IdentificationNumber, ConsumidorFinal.IdentificationNumber, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("La Factura Electrónica de Venta requiere un cliente identificado.");
        }

        ClienteId = customer.ClienteId;
        CustomerIdentificationType = customer.IdentificationType;
        CustomerIdentification = customer.IdentificationNumber;
        CustomerName = customer.Name;
        CustomerEmail = string.IsNullOrWhiteSpace(customer.Email) ? ConsumidorFinal.Email : customer.Email;
    }

    private static string NormalizeDocumentType(string? requestedDocumentType)
    {
        if (string.Equals(requestedDocumentType, "FEV", StringComparison.OrdinalIgnoreCase))
        {
            return "FEV";
        }

        return "POS";
    }
}

public sealed record SaleCustomerInfo(
    Guid? ClienteId,
    string IdentificationType,
    string IdentificationNumber,
    string Name,
    string Email)
{
    public static SaleCustomerInfo ConsumidorFinal() => new(
        null,
        Facturacion.Shared.Dian.ConsumidorFinal.IdentificationType,
        Facturacion.Shared.Dian.ConsumidorFinal.IdentificationNumber,
        Facturacion.Shared.Dian.ConsumidorFinal.Name,
        Facturacion.Shared.Dian.ConsumidorFinal.Email);
}
