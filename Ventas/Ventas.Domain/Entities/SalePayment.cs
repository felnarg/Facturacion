using Facturacion.Shared.Tenant;

namespace Ventas.Domain.Entities;

public class SalePayment : ISucursalEntity
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string SucursalId { get; private set; } = string.Empty;
    public Guid SaleId { get; private set; }
    public string Method { get; private set; } = "efectivo";
    public decimal Amount { get; private set; }
    public string PaymentMeansCode { get; private set; } = "10";
    public int SortOrder { get; private set; }

    private SalePayment()
    {
    }

    public SalePayment(string method, decimal amount, string paymentMeansCode, int sortOrder)
    {
        if (method is not { Length: > 0 })
        {
            throw new ArgumentException("El método de pago es obligatorio.", nameof(method));
        }

        if (amount <= 0)
        {
            throw new ArgumentException("El valor del pago debe ser mayor a cero.", nameof(amount));
        }

        Id = Guid.NewGuid();
        Method = method.Trim().ToLowerInvariant();
        Amount = amount;
        PaymentMeansCode = string.IsNullOrWhiteSpace(paymentMeansCode) ? "10" : paymentMeansCode;
        SortOrder = sortOrder;
    }

    public void AssignTenant(string tenantId)
    {
        TenantId = tenantId;
    }

    public void AssignSucursal(string sucursalId)
    {
        SucursalId = sucursalId;
    }
}
