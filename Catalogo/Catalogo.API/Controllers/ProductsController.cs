using Catalogo.Application.Abstractions;
using Catalogo.Application.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Catalogo.API.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? code,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(code))
        {
            var matches = await _productService.FindByCodeAsync(code, cancellationToken);
            return Ok(matches);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var filtered = await _productService.SearchAsync(search, cancellationToken);
            return Ok(filtered);
        }

        var products = await _productService.GetAllAsync(cancellationToken);
        return Ok(products);
    }

    [HttpGet("by-code")]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetByCode(
        [FromQuery] string code,
        CancellationToken cancellationToken)
    {
        var matches = await _productService.FindByCodeAsync(code ?? string.Empty, cancellationToken);
        return Ok(matches);
    }

    [HttpGet("{id:guid}/history")]
    public async Task<ActionResult<IReadOnlyList<ProductHistoryDto>>> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var history = await _productService.GetHistoryAsync(id, cancellationToken);
        if (history is null)
        {
            return NotFound();
        }

        return Ok(history);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        return Ok(product);
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create([FromBody] CreateProductRequest? dto, CancellationToken cancellationToken)
    {
        if (dto is null)
        {
            return BadRequest(new { error = "La solicitud de producto es obligatoria." });
        }

        try
        {
            var product = await _productService.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { error = "El producto no es válido.", details = ex.Errors.Select(error => error.ErrorMessage).DefaultIfEmpty(ex.Message) });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProductDto>> Update(Guid id, [FromBody] UpdateProductRequest? dto, CancellationToken cancellationToken)
    {
        if (dto is null)
        {
            return BadRequest(new { error = "La solicitud de producto es obligatoria." });
        }

        try
        {
            var product = await _productService.UpdateAsync(id, dto, cancellationToken);
            if (product is null)
            {
                return NotFound();
            }

            return Ok(product);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { error = "El producto no es válido.", details = ex.Errors.Select(error => error.ErrorMessage).DefaultIfEmpty(ex.Message) });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var removed = await _productService.DeleteAsync(id, cancellationToken);
        if (!removed)
        {
            return NotFound();
        }

        return NoContent();
    }
}
