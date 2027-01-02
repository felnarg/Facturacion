using Clientes.Domain.Entities;
using Clientes.Domain.Repositories;
using Clientes.Infrastructure.Data;
using Facturacion.Shared.Customers;
using Microsoft.EntityFrameworkCore;

namespace Clientes.Infrastructure.Repositories;

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly ClientesDbContext _dbContext;

    public CustomerRepository(ClientesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Customers.FirstOrDefaultAsync(customer => customer.Id == id, cancellationToken);
    }

    public async Task<Customer?> GetByIdentificationAsync(
        string identificationNumber,
        CancellationToken cancellationToken = default)
    {
        var normalized = IdentificationNormalizer.Normalize(identificationNumber);
        if (normalized.Length == 0)
        {
            return null;
        }

        var exact = await _dbContext.Customers.AsNoTracking()
            .FirstOrDefaultAsync(
                customer => customer.IdentificationNumber == normalized,
                cancellationToken);
        if (exact is { IdentificationNumber: { Length: > 0 } })
        {
            return exact;
        }

        var customers = await _dbContext.Customers.AsNoTracking()
            .ToListAsync(cancellationToken);

        return customers.FirstOrDefault(customer =>
            IdentificationNormalizer.ExactEquals(customer.IdentificationNumber, normalized));
    }

    public async Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Customers.AsNoTracking()
            .OrderBy(customer => customer.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Customer>> SearchAsync(string search, CancellationToken cancellationToken = default)
    {
        var term = search.Trim();
        var lowered = term.ToLowerInvariant();
        var normalizedIdentification = IdentificationNormalizer.Normalize(term);
        var customers = await _dbContext.Customers.AsNoTracking()
            .OrderBy(customer => customer.Name)
            .ToListAsync(cancellationToken);

        return customers
            .Where(customer =>
                customer.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                customer.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                customer.City.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                customer.Address.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                customer.Phone.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                customer.IdentificationNumber.Contains(lowered, StringComparison.OrdinalIgnoreCase) ||
                (normalizedIdentification.Length > 0 &&
                 IdentificationNormalizer.Normalize(customer.IdentificationNumber)
                     .Contains(normalizedIdentification, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    public async Task AddAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        _dbContext.Customers.Add(customer);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        _dbContext.Customers.Update(customer);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Customer customer, CancellationToken cancellationToken = default)
    {
        _dbContext.Customers.Remove(customer);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
