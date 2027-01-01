using FluentValidation;
using Usuarios.Application.DTOs;
using Usuarios.Domain.Constants;
using Usuarios.Domain.Entities;

namespace Usuarios.Application.Validators;

public sealed class UpdateSupportTicketRequestValidator : AbstractValidator<UpdateSupportTicketRequest>
{
    public UpdateSupportTicketRequestValidator()
    {
        RuleFor(request => request.Status)
            .Must(SupportTicketStatuses.IsKnown)
            .WithMessage("El estado del ticket no es válido.");

        RuleFor(request => request.ResolutionNotes)
            .MaximumLength(SupportTicket.MaxResolutionNotesLength)
            .When(request => request.ResolutionNotes is { Length: > 0 })
            .WithMessage($"Las notas de resolución no pueden superar {SupportTicket.MaxResolutionNotesLength} caracteres.");
    }
}
