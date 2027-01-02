using Compras.Application.DTOs;
using Facturacion.Shared.Customers;
using FluentValidation;

namespace Compras.Application.Validation;

public sealed class CreateSupplierRequestValidator : AbstractValidator<CreateSupplierRequest>
{
    public CreateSupplierRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .WithMessage("El nombre del proveedor es obligatorio.");

        RuleFor(request => request.TaxId)
            .Must(taxId => IdentificationNormalizer.Normalize(taxId) is { Length: > 0 })
            .WithMessage("El NIT o CC del proveedor es obligatorio.");
    }
}

public sealed class UpdateSupplierRequestValidator : AbstractValidator<UpdateSupplierRequest>
{
    public UpdateSupplierRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .WithMessage("El nombre del proveedor es obligatorio.");

        RuleFor(request => request.TaxId)
            .Must(taxId => IdentificationNormalizer.Normalize(taxId) is { Length: > 0 })
            .WithMessage("El NIT o CC del proveedor es obligatorio.");
    }
}
