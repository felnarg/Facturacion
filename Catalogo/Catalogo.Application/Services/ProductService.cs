using System.Text.Json;
using Catalogo.Application.Abstractions;
using Catalogo.Application.DTOs;
using Catalogo.Domain.Entities;
using Catalogo.Domain.Repositories;
using Facturacion.Shared.Events;
using FluentValidation;

namespace Catalogo.Application.Services;

public sealed class ProductService : IProductService
{
    private readonly IProductRepository _repository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IEventBus _eventBus;
    private readonly IValidator<CreateProductRequest> _createValidator;
    private readonly IValidator<UpdateProductRequest> _updateValidator;
    private readonly IProductAuditLogRepository _auditLogRepository;
    private readonly ICurrentUserAccessor _currentUserAccessor;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ProductService(
        IProductRepository repository,
        ICategoryRepository categoryRepository,
        IEventBus eventBus,
        IValidator<CreateProductRequest> createValidator,
        IValidator<UpdateProductRequest> updateValidator,
        IProductAuditLogRepository auditLogRepository,
        ICurrentUserAccessor currentUserAccessor)
    {
        _repository = repository;
        _categoryRepository = categoryRepository;
        _eventBus = eventBus;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _auditLogRepository = auditLogRepository;
        _currentUserAccessor = currentUserAccessor;
    }

    public async Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _repository.GetByIdAsync(id, cancellationToken);
        return product is null ? null : Map(product);
    }

    public async Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var products = await _repository.GetAllAsync(null, cancellationToken);
        return products.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<ProductDto>> SearchAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var products = await _repository.GetAllAsync(search, cancellationToken);
        return products.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<ProductDto>> FindByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var products = await _repository.FindByCodeAsync(code, cancellationToken);
        return products.Select(Map).ToList();
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ValidationException("La solicitud de producto es obligatoria.");
        }

        await ValidateAsync(_createValidator, request, cancellationToken);
        await EnsureCategoryAsync(request.CategoryId, cancellationToken);
        await EnsureBarcodeAvailableAsync(request.Barcode, null, cancellationToken);

        var product = new Product(
            request.Name,
            request.Description,
            request.Price,
            request.SupplierProductCode,
            request.InternalProductCode,
            request.SalePercentage,
            request.ConsumptionTaxPercentage,
            request.WholesaleSalePercentage,
            request.SpecialSalePercentage,
            request.Iva,
            request.IbuaPercentage,
            request.IcuiPercentage,
            request.VolumeMl,
            request.SugarGramsPer100Ml,
            request.CategoryId,
            request.Barcode,
            isIncbExempt: request.IsIncbExempt);
        await _repository.AddAsync(product, cancellationToken);
        await RecordAuditAsync(product.Id, "Created", ProductChangeTracker.SnapshotCreated(product), cancellationToken);

        var createdEvent = new ProductCreated(
            product.Id,
            product.Name,
            product.Price);

        await _eventBus.PublishAsync(createdEvent, "product.created", cancellationToken);

        return Map(product);
    }

    public async Task<ProductDto?> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ValidationException("La solicitud de producto es obligatoria.");
        }

        await ValidateAsync(_updateValidator, request, cancellationToken);
        await EnsureCategoryAsync(request.CategoryId, cancellationToken);
        await EnsureBarcodeAvailableAsync(request.Barcode, id, cancellationToken);

        var product = await _repository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var before = product.CloneSnapshot();
        product.Update(
            request.Name,
            request.Description,
            request.Price,
            request.SupplierProductCode,
            request.InternalProductCode,
            request.SalePercentage,
            request.ConsumptionTaxPercentage,
            request.WholesaleSalePercentage,
            request.SpecialSalePercentage,
            request.Iva,
            request.IbuaPercentage,
            request.IcuiPercentage,
            request.VolumeMl,
            request.SugarGramsPer100Ml,
            request.CategoryId,
            request.Barcode,
            request.IsIncbExempt);
        await _repository.UpdateAsync(product, cancellationToken);
        var changes = ProductChangeTracker.Diff(before, product);
        if (changes.Count > 0)
        {
            await RecordAuditAsync(product.Id, "Updated", changes, cancellationToken);
        }

        var updatedEvent = new ProductUpdated(
            product.Id,
            product.Name,
            product.Price);

        await _eventBus.PublishAsync(updatedEvent, "product.updated", cancellationToken);

        return Map(product);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _repository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return false;
        }

        await RecordAuditAsync(product.Id, "Deactivated", ProductChangeTracker.SnapshotDeactivated(product), cancellationToken);
        await _repository.DeleteAsync(product, cancellationToken);

        var deletedEvent = new ProductDeleted(product.Id);
        await _eventBus.PublishAsync(deletedEvent, "product.deleted", cancellationToken);

        return true;
    }

    public async Task<IReadOnlyList<ProductHistoryDto>?> GetHistoryAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var product = await _repository.GetByIdAsync(id, cancellationToken);
        var logs = await _auditLogRepository.GetByProductIdAsync(id, cancellationToken);
        if (product is null && logs.Count == 0)
        {
            return null;
        }

        return logs.Select(MapHistory).ToList();
    }

    private async Task RecordAuditAsync(
        Guid productId,
        string action,
        IReadOnlyList<ProductFieldChangeDto> changes,
        CancellationToken cancellationToken)
    {
        var log = new ProductAuditLog(
            productId,
            action,
            _currentUserAccessor.GetChangedBy(),
            JsonSerializer.Serialize(changes, JsonOptions));
        await _auditLogRepository.AddAsync(log, cancellationToken);
    }

    private static ProductHistoryDto MapHistory(ProductAuditLog log)
    {
        var changes = JsonSerializer.Deserialize<List<ProductFieldChangeDto>>(log.ChangesJson, JsonOptions)
            ?? [];
        return new ProductHistoryDto(
            log.Id,
            log.ProductId,
            log.Action,
            log.ChangedBy,
            log.ChangedAtUtc,
            changes);
    }

    private async Task EnsureBarcodeAvailableAsync(
        string? barcode,
        Guid? currentProductId,
        CancellationToken cancellationToken)
    {
        if (barcode is not { Length: > 0 })
        {
            return;
        }

        var existing = await _repository.FindByBarcodeAsync(barcode, cancellationToken);
        if (existing is { Id: var existingId } && existingId != currentProductId)
        {
            throw new ValidationException("Ya existe un producto con ese código de barras.");
        }
    }

    private async Task EnsureCategoryAsync(Guid? categoryId, CancellationToken cancellationToken)
    {
        if (categoryId is not { } id || id == Guid.Empty)
        {
            return;
        }

        var exists = await _categoryRepository.ExistsAsync(id, cancellationToken);
        if (!exists)
        {
            throw new ValidationException("La categoría no existe para el tenant autenticado.");
        }
    }

    private static async Task ValidateAsync<T>(IValidator<T> validator, T request, CancellationToken cancellationToken)
    {
        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationException(validation.Errors);
        }
    }

    private static ProductDto Map(Product product)
    {
        return new ProductDto(
            product.Id,
            product.Name,
            product.Description,
            product.Price,
            product.SupplierProductCode,
            product.InternalProductCode,
            product.SalePercentage,
            product.ConsumptionTaxPercentage,
            product.WholesaleSalePercentage,
            product.SpecialSalePercentage,
            product.Iva,
            product.IbuaPercentage,
            product.IcuiPercentage,
            product.CreatedAt,
            product.UpdatedAt,
            product.VolumeMl,
            product.SugarGramsPer100Ml,
            product.CategoryId,
            product.Barcode,
            product.IsIncbExempt);
    }
}
