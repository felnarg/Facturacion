using FluentValidation;
using Facturacion.Shared.Sales;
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

        RuleForEach(request => request.Payments).ChildRules(payment =>
        {
            payment.RuleFor(line => line.Method)
                .Must(method => method is { Length: > 0 })
                .WithMessage("Cada pago debe indicar el método.");
            payment.RuleFor(line => line.Amount)
                .GreaterThan(0)
                .WithMessage("Cada pago debe tener un valor mayor a cero.");
        }).When(request => request.Payments is { Count: > 0 });

        RuleFor(request => request)
            .Must(HasCreditCustomer)
            .WithMessage("La venta a crédito requiere un cliente identificado (CC o NIT).");
    }

    private static bool HasCreditCustomer(CreateSaleRequest request)
    {
        var isCredit = SalePaymentSplitter.IsCredit(request.PaymentMethod) ||
                       SalePaymentSplitter.IsCredit(request.PaymentMeans) ||
                       string.Equals(request.PaymentForm, "2", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(request.PaymentForm, "credito", StringComparison.OrdinalIgnoreCase) ||
                       (request.Payments ?? []).Any(payment => SalePaymentSplitter.IsCredit(payment.Method));

        if (!isCredit)
        {
            return true;
        }

        return request is
        {
            CustomerIdentificationType: { Length: > 0 },
            CustomerIdentification: { Length: > 0 }
        } && request.CustomerIdentification != "222222222222";
    }
}
