using Compras.Application.DTOs;
using FluentValidation;

namespace Compras.Application.Validation;

public sealed class CreatePurchaseRequestValidator : AbstractValidator<CreatePurchaseRequest>
{
    public CreatePurchaseRequestValidator()
    {
        RuleFor(request => request.ProductId)
            .NotEmpty()
            .WithMessage("El producto es obligatorio.");

        RuleFor(request => request.InternalProductCode)
            .GreaterThan(0)
            .WithMessage("El código interno es obligatorio.");

        RuleFor(request => request.ProductName)
            .NotEmpty()
            .WithMessage("El nombre del producto es obligatorio.");

        RuleFor(request => request.Quantity)
            .GreaterThan(0)
            .WithMessage("La cantidad debe ser mayor a cero.");

        RuleFor(request => request.SupplierId)
            .NotEmpty()
            .WithMessage("El proveedor es obligatorio.");

        RuleFor(request => request.SupplierInvoiceNumber)
            .NotEmpty()
            .WithMessage("El número de factura es obligatorio.");

        RuleFor(request => request.UnitCost)
            .GreaterThan(0)
            .WithMessage("El costo unitario debe ser mayor a cero.");
    }
}
