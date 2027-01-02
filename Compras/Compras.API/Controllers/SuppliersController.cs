using Compras.Application.Abstractions;
using Compras.Application.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Compras.API.Controllers;

[ApiController]
[Route("api/suppliers")]
public sealed class SuppliersController : ControllerBase
{
    private readonly ISupplierService _supplierService;

    public SuppliersController(ISupplierService supplierService)
    {
        _supplierService = supplierService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SupplierDto>>> GetAll(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var suppliers = await _supplierService.GetAllAsync(search, cancellationToken);
        return Ok(suppliers);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SupplierDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var supplier = await _supplierService.GetByIdAsync(id, cancellationToken);
        if (supplier is null)
        {
            return NotFound();
        }

        return Ok(supplier);
    }

    [HttpPost]
    public async Task<ActionResult<SupplierDto>> Create(
        CreateSupplierRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var supplier = await _supplierService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = supplier.Id }, supplier);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { error = ex.Errors.FirstOrDefault()?.ErrorMessage ?? "El NIT o CC del proveedor es obligatorio." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SupplierDto>> Update(
        Guid id,
        UpdateSupplierRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var supplier = await _supplierService.UpdateAsync(id, request, cancellationToken);
            if (supplier is null)
            {
                return NotFound();
            }

            return Ok(supplier);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { error = ex.Errors.FirstOrDefault()?.ErrorMessage ?? "El NIT o CC del proveedor es obligatorio." });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var removed = await _supplierService.DeleteAsync(id, cancellationToken);
        if (!removed)
        {
            return NotFound();
        }

        return NoContent();
    }
}
