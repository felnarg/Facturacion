using Clientes.Application.Abstractions;
using Clientes.Application.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Clientes.API.Controllers;

[ApiController]
[Route("api/customers")]
public sealed class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;

    public CustomersController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetAll(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var customers = string.IsNullOrWhiteSpace(search)
            ? await _customerService.GetAllAsync(cancellationToken)
            : await _customerService.SearchAsync(search, cancellationToken);

        return Ok(customers);
    }

    [HttpGet("by-identification")]
    public async Task<ActionResult<CustomerDto>> GetByIdentification(
        [FromQuery] string number,
        CancellationToken cancellationToken)
    {
        if (number is not { Length: > 0 })
        {
            return NotFound();
        }

        var customer = await _customerService.GetByIdentificationAsync(number, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        return Ok(customer);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var customer = await _customerService.GetByIdAsync(id, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        return Ok(customer);
    }

    [HttpGet("{id:guid}/credit-approval")]
    public async Task<ActionResult<object>> GetCreditApproval(Guid id, CancellationToken cancellationToken)
    {
        var approval = await _customerService.GetCreditApprovalAsync(id, cancellationToken);
        if (approval is null)
        {
            return NotFound();
        }

        return Ok(new { customerId = id, isCreditApproved = approval.Value });
    }

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create(CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = await _customerService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CustomerDto>> Update(
        Guid id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var customer = await _customerService.UpdateAsync(id, request, cancellationToken);
        if (customer is null)
        {
            return NotFound();
        }

        return Ok(customer);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await _customerService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
