using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Notificaciones.Application.Abstractions;
using Notificaciones.Domain.Entities;

namespace Notificaciones.API.Controllers;

[ApiController]
[Route("api/notificaciones/internas")]
public sealed class InternalNotificationsController : ControllerBase
{
    private readonly IInternalNotificationService _service;

    public InternalNotificationsController(IInternalNotificationService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var roles))
        {
            return Unauthorized();
        }

        if (!InternalNotificationRoles.IsAdministrator(roles))
        {
            return Ok(new { notifications = Array.Empty<object>(), unreadCount = 0 });
        }

        var result = await _service.ListForCurrentUserAsync(userId, roles, cancellationToken);
        return Ok(result);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var roles))
        {
            return Unauthorized();
        }

        var unreadCount = await _service.CountUnreadAsync(userId, roles, cancellationToken);
        return Ok(new { unreadCount });
    }

    [HttpPut("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var roles))
        {
            return Unauthorized();
        }

        if (!InternalNotificationRoles.IsAdministrator(roles))
        {
            return Forbid();
        }

        var updated = await _service.MarkAsReadAsync(id, userId, roles, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(out var userId, out var roles))
        {
            return Unauthorized();
        }

        if (!InternalNotificationRoles.IsAdministrator(roles))
        {
            return Forbid();
        }

        var updated = await _service.MarkAllAsReadAsync(userId, roles, cancellationToken);
        return Ok(new { updated });
    }

    private bool TryGetCurrentUser(out Guid userId, out IReadOnlyList<string> roles)
    {
        userId = Guid.Empty;
        roles = [];

        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (subject is not { Length: > 0 } || !Guid.TryParse(subject, out userId))
        {
            return false;
        }

        roles = User.FindAll(ClaimTypes.Role)
            .Concat(User.FindAll("role"))
            .Select(claim => claim.Value)
            .Where(value => value is { Length: > 0 })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return true;
    }
}
