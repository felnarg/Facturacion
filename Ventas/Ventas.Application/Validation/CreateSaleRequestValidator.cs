using FluentValidation;
using Ventas.Application.DTOs;

namespace Ventas.Application.Validation;

public sealed class CreateSaleRequestValidator : AbstractValidator<CreateSaleRequest>
{
    public CreateSaleRequestValidator()
    {
        RuleFor(request => request.Items)
            .NotEmpty()
            .WithMessage("La venta debe tener al menos un item.");

        RuleForEach(request => request.Items).ChildRules(item =>
        {
            item.RuleFor(line => line.ProductId).NotEmpty();
            item.RuleFor(line => line.Quantity).GreaterThan(0);
            item.RuleFor(line => line.Discount).GreaterThanOrEqualTo(0);
        });

        RuleFor(request => request.PlasticBagCount)
            .GreaterThanOrEqualTo(0);

        RuleFor(request => request.RequestedDocumentType)
            .Must(type => type is null ||
                          type.Equals("POS", StringComparison.OrdinalIgnoreCase) ||
                          type.Equals("FEV", StringComparison.OrdinalIgnoreCase))
            .WithMessage("El tipo de documento debe ser POS o FEV.");

        RuleFor(request => request)
            .Must(HasIdentifiedCustomerForInvoice)
            .WithMessage("La Factura Electrónica de Venta requiere identificación del cliente.");

        RuleFor(request => request)
            .Must(HasCreditCustomer)
            .WithMessage("La venta a crédito requiere CC o NIT.");
    }

    private static bool HasIdentifiedCustomerForInvoice(CreateSaleRequest request)
    {
        if (!string.Equals(request.RequestedDocumentType, "FEV", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return request is
        {
            CustomerIdentification: { Length: > 0 },
            CustomerName: { Length: > 0 }
        } && request.CustomerIdentification != "222222222222";
    }

    private static bool HasCreditCustomer(CreateSaleRequest request)
    {
        var isCredit = string.Equals(request.PaymentMethod, "credito", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(request.PaymentForm, "2", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(request.PaymentForm, "credito", StringComparison.OrdinalIgnoreCase);

        if (!isCredit)
        {
            return true;
        }

        return request is
        {
            CustomerIdentificationType: { Length: > 0 },
            CustomerIdentification: { Length: > 0 }
        };
    }
}
