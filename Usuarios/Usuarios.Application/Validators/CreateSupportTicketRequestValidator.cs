using FluentValidation;
using Usuarios.Application.DTOs;
using Usuarios.Domain.Entities;

namespace Usuarios.Application.Validators;

public sealed class CreateSupportTicketRequestValidator : AbstractValidator<CreateSupportTicketRequest>
{
    public CreateSupportTicketRequestValidator()
    {
        RuleFor(request => request.Description)
            .Must(description => description is { Length: > 0 })
            .WithMessage("Describe el problema encontrado.")
            .Must(description => (description?.Trim().Length ?? 0) >= SupportTicket.MinDescriptionLength)
            .WithMessage($"La descripción debe tener al menos {SupportTicket.MinDescriptionLength} caracteres.")
            .Must(description => (description?.Trim().Length ?? 0) <= SupportTicket.MaxDescriptionLength)
            .WithMessage($"La descripción no puede superar {SupportTicket.MaxDescriptionLength} caracteres.");

        RuleFor(request => request.Route)
            .MaximumLength(SupportTicket.MaxRouteLength)
            .When(request => request.Route is { Length: > 0 })
            .WithMessage($"La ruta no puede superar {SupportTicket.MaxRouteLength} caracteres.");
    }
}
