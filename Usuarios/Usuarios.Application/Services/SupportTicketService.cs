using FluentValidation;
using Facturacion.Shared.Tenant;
using Usuarios.Application.Abstractions;
using Usuarios.Application.DTOs;
using Usuarios.Domain.Constants;
using Usuarios.Domain.Entities;
using Usuarios.Domain.Repositories;

namespace Usuarios.Application.Services;

public sealed class SupportTicketService : ISupportTicketService
{
    private readonly ISupportTicketRepository _repository;
    private readonly ITenantContext _tenantContext;
    private readonly IValidator<CreateSupportTicketRequest> _createValidator;
    private readonly IValidator<UpdateSupportTicketRequest> _updateValidator;

    public SupportTicketService(
        ISupportTicketRepository repository,
        ITenantContext tenantContext,
        IValidator<CreateSupportTicketRequest> createValidator,
        IValidator<UpdateSupportTicketRequest> updateValidator)
    {
        _repository = repository;
        _tenantContext = tenantContext;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<SupportTicketDto> CreateAsync(
        CreateSupportTicketRequest request,
        SupportTicketActor actor,
        CancellationToken cancellationToken = default)
    {
        EnsureActor(actor);
        await ValidateAsync(_createValidator, request, cancellationToken);

        var sequence = await _repository.CountForCurrentTenantAsync(cancellationToken) + 1;
        var ticketNumber = $"TK-{sequence:D4}";
        var ticket = SupportTicket.Create(
            actor.UserId,
            actor.Email,
            actor.Name,
            request.Route ?? "/",
            request.Description,
            ticketNumber);

        var tenantId = TenantPersistence.ResolveTenantId(_tenantContext);
        ticket.AssignTenant(tenantId);

        await _repository.AddAsync(ticket, cancellationToken);
        return Map(ticket);
    }

    public async Task<IReadOnlyList<SupportTicketDto>> ListAsync(
        SupportTicketActor actor,
        string? status,
        CancellationToken cancellationToken = default)
    {
        EnsureActor(actor);

        if (status is { Length: > 0 } && !SupportTicketStatuses.IsKnown(status))
        {
            throw new ArgumentException("El estado del ticket no es válido.", nameof(status));
        }

        var userFilter = actor.CanReviewAll ? (Guid?)null : actor.UserId;
        var tickets = await _repository.ListAsync(userFilter, status, cancellationToken);
        return tickets.Select(Map).ToList();
    }

    public async Task<SupportTicketDto> UpdateAsync(
        Guid id,
        UpdateSupportTicketRequest request,
        SupportTicketActor actor,
        CancellationToken cancellationToken = default)
    {
        EnsureActor(actor);

        if (!actor.CanReviewAll)
        {
            throw new UnauthorizedAccessException("Solo un administrador puede revisar tickets.");
        }

        await ValidateAsync(_updateValidator, request, cancellationToken);

        var ticket = await _repository.GetByIdAsync(id, cancellationToken);
        if (ticket is not { Id: var ticketId } || ticketId != id)
        {
            throw new InvalidOperationException("Ticket no encontrado.");
        }

        ticket.UpdateStatus(request.Status, request.ResolutionNotes);
        await _repository.UpdateAsync(ticket, cancellationToken);
        return Map(ticket);
    }

    private static void EnsureActor(SupportTicketActor actor)
    {
        if (actor is not { UserId: var userId, Email: { Length: > 0 } } || userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("No se pudo identificar al usuario autenticado.");
        }
    }

    private static async Task ValidateAsync<T>(
        IValidator<T> validator,
        T request,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new ArgumentException("La solicitud es obligatoria.");
        }

        var result = await validator.ValidateAsync(request, cancellationToken);
        if (!result.IsValid)
        {
            throw new ArgumentException(string.Join(" ", result.Errors.Select(error => error.ErrorMessage)));
        }
    }

    private static SupportTicketDto Map(SupportTicket ticket) =>
        new(
            ticket.Id,
            ticket.TicketNumber,
            ticket.UserId,
            ticket.UserEmail,
            ticket.UserName,
            ticket.Route,
            ticket.Description,
            ticket.Status,
            ticket.ResolutionNotes,
            DateTime.SpecifyKind(ticket.CreatedAtUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(ticket.UpdatedAtUtc, DateTimeKind.Utc),
            ticket.ResolvedAtUtc is { } resolved
                ? DateTime.SpecifyKind(resolved, DateTimeKind.Utc)
                : null);
}
