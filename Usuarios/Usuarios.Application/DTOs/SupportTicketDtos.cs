namespace Usuarios.Application.DTOs;

public sealed record CreateSupportTicketRequest(string Description, string? Route);

public sealed record UpdateSupportTicketRequest(string Status, string? ResolutionNotes);

public sealed record SupportTicketActor(
    Guid UserId,
    string Email,
    string Name,
    bool CanReviewAll);

public sealed record SupportTicketDto(
    Guid Id,
    string TicketNumber,
    Guid UserId,
    string UserEmail,
    string UserName,
    string Route,
    string Description,
    string Status,
    string? ResolutionNotes,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? ResolvedAtUtc);
