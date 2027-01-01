using Inventario.Application.Abstractions;
using Inventario.Application.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.API.Controllers;

[ApiController]
[Route("api/movements")]
public sealed class InventoryMovementsController : ControllerBase
{
    private readonly IStockService _stockService;

    public InventoryMovementsController(IStockService stockService)
    {
        _stockService = stockService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StockMovementDto>>> Get(
        [FromQuery] Guid? productId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var movements = await _stockService.GetMovementsAsync(productId, from, to, limit, cancellationToken);
        return Ok(movements);
    }
}
