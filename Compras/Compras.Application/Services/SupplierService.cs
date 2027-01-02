using Compras.Application.Abstractions;
using Compras.Application.DTOs;
using Compras.Domain.Entities;
using Compras.Domain.Repositories;
using FluentValidation;

namespace Compras.Application.Services;

public sealed class SupplierService : ISupplierService
{
    private readonly ISupplierRepository _repository;
    private readonly IValidator<CreateSupplierRequest> _createValidator;
    private readonly IValidator<UpdateSupplierRequest> _updateValidator;

    public SupplierService(
        ISupplierRepository repository,
        IValidator<CreateSupplierRequest> createValidator,
        IValidator<UpdateSupplierRequest> updateValidator)
    {
        _repository = repository;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IReadOnlyList<SupplierDto>> GetAllAsync(string? search, CancellationToken cancellationToken = default)
    {
        var suppliers = await _repository.GetAllAsync(search, cancellationToken);
        return suppliers.Select(Map).ToList();
    }

    public async Task<SupplierDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var supplier = await _repository.GetByIdAsync(id, cancellationToken);
        return supplier is null ? null : Map(supplier);
    }

    public async Task<SupplierDto> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateAsync(_createValidator, request, cancellationToken);
        var supplier = new Supplier(
            request.Name,
            request.ContactName,
            request.Phone,
            request.Email,
            request.Address,
            request.TaxId);
        await _repository.AddAsync(supplier, cancellationToken);
        return Map(supplier);
    }

    public async Task<SupplierDto?> UpdateAsync(Guid id, UpdateSupplierRequest request, CancellationToken cancellationToken = default)
    {
        await ValidateAsync(_updateValidator, request, cancellationToken);
        var supplier = await _repository.GetByIdAsync(id, cancellationToken);
        if (supplier is null)
        {
            return null;
        }

        supplier.Update(
            request.Name,
            request.ContactName,
            request.Phone,
            request.Email,
            request.Address,
            request.TaxId);

        await _repository.UpdateAsync(supplier, cancellationToken);
        return Map(supplier);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var supplier = await _repository.GetByIdAsync(id, cancellationToken);
        if (supplier is null)
        {
            return false;
        }

        await _repository.DeleteAsync(supplier, cancellationToken);
        return true;
    }

    private static async Task ValidateAsync<T>(IValidator<T> validator, T request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationException(validation.Errors);
        }
    }

    private static SupplierDto Map(Supplier supplier)
    {
        return new SupplierDto(
            supplier.Id,
            supplier.Name,
            supplier.ContactName,
            supplier.Phone,
            supplier.Email,
            supplier.Address,
            supplier.TaxId);
    }
}
