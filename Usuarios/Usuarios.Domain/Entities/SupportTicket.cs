using Facturacion.Shared.Tenant;
using Usuarios.Domain.Constants;

namespace Usuarios.Domain.Entities;

public sealed class SupportTicket : ITenantEntity
{
    public const int MinDescriptionLength = 5;
    public const int MaxDescriptionLength = 2000;
    public const int MaxRouteLength = 500;
    public const int MaxResolutionNotesLength = 2000;

    public Guid Id { get; private set; }
    public string TenantId { get; private set; } = string.Empty;
    public string TicketNumber { get; private set; } = string.Empty;
    public Guid UserId { get; private set; }
    public string UserEmail { get; private set; } = string.Empty;
    public string UserName { get; private set; } = string.Empty;
    public string Route { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Status { get; private set; } = SupportTicketStatuses.Abierto;
    public string? ResolutionNotes { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public DateTime? ResolvedAtUtc { get; private set; }

    private SupportTicket()
    {
    }

    public static SupportTicket Create(
        Guid userId,
        string userEmail,
        string userName,
        string route,
        string description,
        string ticketNumber)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("El usuario es obligatorio.", nameof(userId));
        }

        if (userEmail is not { Length: > 0 })
        {
            throw new ArgumentException("El email del usuario es obligatorio.", nameof(userEmail));
        }

        var trimmedDescription = description?.Trim() ?? string.Empty;
        if (trimmedDescription.Length < MinDescriptionLength || trimmedDescription.Length > MaxDescriptionLength)
        {
            throw new ArgumentException(
                $"La descripción debe tener entre {MinDescriptionLength} y {MaxDescriptionLength} caracteres.",
                nameof(description));
        }

        if (ticketNumber is not { Length: > 0 })
        {
            throw new ArgumentException("El número de ticket es obligatorio.", nameof(ticketNumber));
        }

        var now = DateTime.UtcNow;
        var normalizedRoute = string.IsNullOrWhiteSpace(route) ? "/" : route.Trim();
        if (normalizedRoute.Length > MaxRouteLength)
        {
            normalizedRoute = normalizedRoute[..MaxRouteLength];
        }

        return new SupportTicket
        {
            Id = Guid.NewGuid(),
            TicketNumber = ticketNumber.Trim(),
            UserId = userId,
            UserEmail = userEmail.Trim().ToLowerInvariant(),
            UserName = string.IsNullOrWhiteSpace(userName) ? userEmail.Trim() : userName.Trim(),
            Route = normalizedRoute,
            Description = trimmedDescription,
            Status = SupportTicketStatuses.Abierto,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public void AssignTenant(string tenantId)
    {
        TenantId = tenantId;
    }

    public void UpdateStatus(string status, string? resolutionNotes)
    {
        if (!SupportTicketStatuses.CanTransition(Status, status))
        {
            throw new ArgumentException(
                $"No se puede cambiar el ticket de '{Status}' a '{status}'.");
        }

        Status = status;
        ResolutionNotes = string.IsNullOrWhiteSpace(resolutionNotes)
            ? ResolutionNotes
            : resolutionNotes.Trim();

        if (ResolutionNotes is { Length: > MaxResolutionNotesLength })
        {
            throw new ArgumentException(
                $"Las notas de resolución no pueden superar {MaxResolutionNotesLength} caracteres.",
                nameof(resolutionNotes));
        }

        var now = DateTime.UtcNow;
        UpdatedAtUtc = now;
        ResolvedAtUtc = status == SupportTicketStatuses.Resuelto ? now : null;
    }
}
