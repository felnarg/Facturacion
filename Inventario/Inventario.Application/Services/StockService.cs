using Inventario.Application.Abstractions;
using Inventario.Application.DTOs;
using Inventario.Domain.Entities;
using Inventario.Domain.Repositories;
using Facturacion.Shared.Events;

namespace Inventario.Application.Services;

public sealed class StockService : IStockService
{
    private readonly IStockRepository _repository;
    private readonly IEventBus _eventBus;

    public StockService(IStockRepository repository, IEventBus eventBus)
    {
        _repository = repository;
        _eventBus = eventBus;
    }

    public async Task<StockDto?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var stock = await _repository.GetByProductIdAsync(productId, cancellationToken);
        return stock is null ? null : Map(stock);
    }

    public async Task<IReadOnlyList<StockDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var stocks = await _repository.GetAllAsync(cancellationToken);
        return stocks.Select(Map).ToList();
    }

    public async Task<StockDto> CreateForProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var existing = await _repository.GetByProductIdAsync(productId, cancellationToken);
        if (existing is not null)
        {
            return Map(existing);
        }

        var stock = new Stock(productId);
        var movement = new StockMovement(
            productId,
            StockMovementTypes.Adjustment,
            "Product",
            productId,
            0,
            0m,
            0,
            "Alta de producto en inventario");

        await _repository.AddStockWithMovementAsync(stock, movement, cancellationToken);

        return Map(stock);
    }

    public async Task<StockDto?> IncreaseAsync(
        Guid productId,
        int quantity,
        Guid? referenceId,
        decimal unitCost = 0m,
        CancellationToken cancellationToken = default)
    {
        var stock = await _repository.GetByProductIdAsync(productId, cancellationToken);
        if (stock is null)
        {
            return null;
        }

        stock.Increase(quantity);
        var isPurchase = referenceId is { } purchaseId && purchaseId != Guid.Empty;
        var movement = new StockMovement(
            productId,
            isPurchase ? StockMovementTypes.PurchaseIn : StockMovementTypes.Adjustment,
            isPurchase ? "Purchase" : "Adjustment",
            referenceId,
            quantity,
            isPurchase ? unitCost : 0m,
            stock.Quantity,
            isPurchase ? "Entrada por compra recibida" : "Ajuste de aumento");

        await _repository.UpdateStockWithMovementAsync(stock, movement, cancellationToken);
        return Map(stock);
    }

    public async Task<StockDto?> DecreaseAsync(
        Guid productId,
        int quantity,
        Guid? referenceId,
        string? productName = null,
        string? productCode = null,
        CancellationToken cancellationToken = default)
    {
        var stock = await _repository.GetByProductIdAsync(productId, cancellationToken);
        if (stock is null)
        {
            await CreateForProductAsync(productId, cancellationToken);
            stock = await _repository.GetByProductIdAsync(productId, cancellationToken);
            if (stock is null)
            {
                return null;
            }
        }

        var previousQuantity = stock.Quantity;
        stock.Decrease(quantity);
        var isSale = referenceId is { } saleId && saleId != Guid.Empty;
        var movement = new StockMovement(
            productId,
            isSale ? StockMovementTypes.SaleOut : StockMovementTypes.Adjustment,
            isSale ? "Sale" : "Adjustment",
            referenceId,
            -quantity,
            0m,
            stock.Quantity,
            isSale ? "Salida por venta" : "Ajuste de disminución");

        await _repository.UpdateStockWithMovementAsync(stock, movement, cancellationToken);

        if (isSale && stock.Quantity < 0 && referenceId is { } completedSaleId)
        {
            var warning = new NegativeStockDetected(
                completedSaleId,
                productId,
                productName?.Trim() ?? string.Empty,
                productCode?.Trim() ?? string.Empty,
                previousQuantity,
                quantity,
                stock.Quantity);
            await _eventBus.PublishAsync(warning, "inventory.negative-stock", cancellationToken);
        }

        return Map(stock);
    }

    public async Task<StockDto?> SetAsync(Guid productId, int quantity, CancellationToken cancellationToken = default)
    {
        var stock = await _repository.GetByProductIdAsync(productId, cancellationToken);
        if (stock is null)
        {
            return null;
        }

        var previousQuantity = stock.Quantity;
        var diff = quantity - previousQuantity;

        if (diff == 0)
        {
            return Map(stock);
        }

        stock.SetQuantity(quantity);
        var movement = new StockMovement(
            productId,
            StockMovementTypes.Adjustment,
            "Adjustment",
            null,
            diff,
            0m,
            stock.Quantity,
            "Ajuste de cantidad");

        await _repository.UpdateStockWithMovementAsync(stock, movement, cancellationToken);
        return Map(stock);
    }

    public async Task<IReadOnlyList<StockMovementDto>> GetMovementsAsync(
        Guid? productId,
        DateTime? fromUtc,
        DateTime? toUtc,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var movements = await _repository.GetMovementsAsync(productId, fromUtc, toUtc, limit, cancellationToken);
        return movements.Select(movement => new StockMovementDto(
            movement.Id,
            movement.ProductId,
            movement.MovementType,
            movement.ReferenceType,
            movement.ReferenceId,
            movement.QuantityDelta,
            movement.UnitCost,
            movement.BalanceAfter,
            movement.Notes,
            movement.CreatedAtUtc)).ToList();
    }

    private static StockDto Map(Stock stock)
    {
        return new StockDto(
            stock.ProductId,
            stock.Quantity,
            stock.CreatedAt,
            stock.UpdatedAt);
    }
}
