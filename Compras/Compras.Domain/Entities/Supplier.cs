using Facturacion.Shared.Customers;
using Facturacion.Shared.Tenant;

namespace Compras.Domain.Entities;

public class Supplier : ITenantEntity
{
    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string ContactName { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Address { get; private set; } = string.Empty;
    public string TaxId { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    private Supplier()
    {
    }

    public Supplier(string name, string contactName, string phone, string email, string address, string taxId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre del proveedor es obligatorio.", nameof(name));
        }

        Id = Guid.NewGuid();
        SetCoreFields(name, contactName, phone, email, address, taxId);
        CreatedAt = DateTime.UtcNow;
    }

    public void Update(string name, string contactName, string phone, string email, string address, string taxId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("El nombre del proveedor es obligatorio.", nameof(name));
        }

        SetCoreFields(name, contactName, phone, email, address, taxId);
    }

    public void AssignTenant(string tenantId)
    {
        TenantId = tenantId;
    }

    private void SetCoreFields(
        string name,
        string contactName,
        string phone,
        string email,
        string address,
        string taxId)
    {
        var normalizedTaxId = IdentificationNormalizer.Normalize(taxId);
        if (normalizedTaxId is not { Length: > 0 })
        {
            throw new ArgumentException("El NIT o CC del proveedor es obligatorio.", nameof(taxId));
        }

        Name = name.Trim();
        ContactName = contactName?.Trim() ?? string.Empty;
        Phone = phone?.Trim() ?? string.Empty;
        Email = email?.Trim() ?? string.Empty;
        Address = address?.Trim() ?? string.Empty;
        TaxId = normalizedTaxId;
    }
}
