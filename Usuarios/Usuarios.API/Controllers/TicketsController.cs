using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Usuarios.Application.Abstractions;
using Usuarios.Application.DTOs;
using Usuarios.Domain.Constants;

namespace Usuarios.API.Controllers;

/// <summary>
/// Tickets de soporte reportados desde la aplicación web.
/// </summary>
[ApiController]
[Route("api/tickets")]
[Produces("application/json")]
[Authorize]
public sealed class TicketsController : ControllerBase
{
    private readonly ISupportTicketService _ticketService;

    public TicketsController(ISupportTicketService ticketService)
    {
        _ticketService = ticketService;
    }

    /// <summary>
    /// Crea un ticket para el usuario y tenant autenticados.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(SupportTicketDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SupportTicketDto>> Create(
        CreateSupportTicketRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var ticket = await _ticketService.CreateAsync(request, ReadActor(), cancellationToken);
            return Created($"/api/tickets/{ticket.Id}", ticket);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Lista tickets del tenant. Un administrador ve todos; el resto ve los propios.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SupportTicketDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SupportTicketDto>>> List(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        try
        {
            var tickets = await _ticketService.ListAsync(ReadActor(), status, cancellationToken);
            return Ok(tickets);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Actualiza el estado y las notas de resolución de un ticket.
    /// </summary>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType(typeof(SupportTicketDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupportTicketDto>> Update(
        Guid id,
        UpdateSupportTicketRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var ticket = await _ticketService.UpdateAsync(id, request, ReadActor(), cancellationToken);
            return Ok(ticket);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    private SupportTicketActor ReadActor()
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue("sub");

        Guid.TryParse(userIdValue, out var userId);

        var email = User.FindFirstValue(ClaimTypes.Email)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Email)
            ?? User.FindFirstValue("email")
            ?? string.Empty;

        var name = User.FindFirstValue(ClaimTypes.Name)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Name)
            ?? User.FindFirstValue("name")
            ?? email;

        return new SupportTicketActor(userId, email, name, CanReviewAll());
    }

    private bool CanReviewAll()
    {
        var roles = User.FindAll(ClaimTypes.Role)
            .Concat(User.FindAll("role"))
            .Select(claim => claim.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return roles.Contains(RoleCodes.SuperAdmin) || roles.Contains(RoleCodes.StoreManager);
    }
}
