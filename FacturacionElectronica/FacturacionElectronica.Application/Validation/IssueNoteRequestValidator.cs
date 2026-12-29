using FacturacionElectronica.Application.Services;
using FacturacionElectronica.Domain.Enums;
using FluentValidation;

namespace FacturacionElectronica.Application.Validation;

public sealed class IssueNoteRequestValidator : AbstractValidator<IssueNoteRequest>
{
    public IssueNoteRequestValidator()
    {
        RuleFor(x => x.DocumentoReferenciaId).NotEmpty();
        RuleFor(x => x.TipoDocumento)
            .Must(t => t is TipoDocumento.NotaCredito or TipoDocumento.NotaDebito or TipoDocumento.NotaAjustePos)
            .WithMessage("El tipo debe ser NotaCredito, NotaDebito o NotaAjustePos.");
        RuleFor(x => x.CodigoDiscrepancia).NotEmpty().MaximumLength(10);
        RuleFor(x => x.DescripcionDiscrepancia).NotEmpty().MaximumLength(500);
    }
}
