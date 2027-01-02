using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Ventas.Application.Abstractions;
using Ventas.Application.DTOs;

namespace Ventas.API.Controllers;

[ApiController]
[Route("api/sales")]
public sealed class SalesController : ControllerBase
{
    private readonly ISaleService _saleService;

    public SalesController(ISaleService saleService)
    {
        _saleService = saleService;
    }

    [HttpGet("tax-config")]
    public ActionResult<TaxConfigDto> GetTaxConfig()
    {
        return Ok(_saleService.GetTaxConfig());
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SaleDto>>> GetAll(
        [FromQuery] Guid? customerId,
        [FromQuery] string? customerIdentification,
        [FromQuery] string? identification,
        CancellationToken cancellationToken)
    {
        if (customerId is { } id && id != Guid.Empty
            || customerIdentification is { Length: > 0 }
            || identification is { Length: > 0 })
        {
            var filtered = await _saleService.GetByCustomerAsync(
                customerId,
                customerIdentification ?? identification,
                cancellationToken);
            return Ok(filtered);
        }

        var sales = await _saleService.GetAllAsync(cancellationToken);
        return Ok(sales);
    }

    [HttpGet("by-customer")]
    public async Task<ActionResult<IReadOnlyList<SaleDto>>> GetByCustomer(
        [FromQuery] Guid? customerId,
        [FromQuery] string? identification,
        [FromQuery] string? customerIdentification,
        CancellationToken cancellationToken)
    {
        var sales = await _saleService.GetByCustomerAsync(
            customerId,
            identification ?? customerIdentification,
            cancellationToken);
        return Ok(sales);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SaleDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var sale = await _saleService.GetByIdAsync(id, cancellationToken);
        if (sale is null)
        {
            return NotFound();
        }

        return Ok(sale);
    }

    [HttpPost]
    public async Task<ActionResult<SaleDto>> Create(CreateSaleRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var sale = await _saleService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = sale.Id }, sale);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { error = "La venta no es válida.", details = ex.Errors.Select(error => error.ErrorMessage) });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
