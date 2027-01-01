using Facturacion.Shared.Dian;

namespace Facturacion.Shared.Sales;

public sealed record ResolvedSalePayment(
    string Method,
    decimal Amount,
    string PaymentForm,
    string PaymentMeansCode,
    string PaymentMeansName);

public static class SalePaymentSplitter
{
    public static bool IsCredit(string? method)
    {
        return string.Equals(method, "credito", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(method, DianPaymentCatalog.Credito, StringComparison.OrdinalIgnoreCase);
    }

    public static string NormalizeMethod(string? method)
    {
        if (method is not { Length: > 0 })
        {
            return "efectivo";
        }

        var normalized = method.Trim().ToLowerInvariant();
        return normalized == "datafono" ? "tarjeta_debito" : normalized;
    }

    public static IReadOnlyList<ResolvedSalePayment> Resolve(
        IReadOnlyList<(string Method, decimal Amount)>? payments,
        string? paymentMethod,
        string? paymentMeans,
        string? paymentForm,
        decimal grandTotal)
    {
        if (payments is { Count: > 0 })
        {
            return payments
                .Select(payment => ResolveOne(payment.Method, payment.Amount))
                .ToList();
        }

        var method = NormalizeMethod(paymentMeans ?? paymentMethod);
        var form = DianPaymentCatalog.ResolvePaymentForm(paymentForm, method);
        return
        [
            new ResolvedSalePayment(
                method,
                grandTotal,
                form,
                DianPaymentCatalog.ResolvePaymentMeansCode(method),
                DianPaymentCatalog.ResolvePaymentMeansName(method))
        ];
    }

    public static decimal CoveredAmount(IEnumerable<ResolvedSalePayment> payments)
    {
        return payments.Sum(payment => payment.Amount);
    }

    public static decimal CreditAmount(IEnumerable<ResolvedSalePayment> payments)
    {
        return payments.Where(payment => IsCredit(payment.Method)).Sum(payment => payment.Amount);
    }

    public static bool HasCredit(IEnumerable<ResolvedSalePayment> payments)
    {
        return payments.Any(payment => IsCredit(payment.Method));
    }

    public static string ResolveSalePaymentForm(IReadOnlyList<ResolvedSalePayment> payments)
    {
        return HasCredit(payments) ? DianPaymentCatalog.Credito : DianPaymentCatalog.Contado;
    }

    public static ResolvedSalePayment Primary(IReadOnlyList<ResolvedSalePayment> payments)
    {
        return payments.FirstOrDefault(payment => !IsCredit(payment.Method)) ?? payments[0];
    }

    private static ResolvedSalePayment ResolveOne(string method, decimal amount)
    {
        var normalized = NormalizeMethod(method);
        var form = IsCredit(normalized) ? DianPaymentCatalog.Credito : DianPaymentCatalog.Contado;
        return new ResolvedSalePayment(
            normalized,
            amount,
            form,
            DianPaymentCatalog.ResolvePaymentMeansCode(normalized),
            DianPaymentCatalog.ResolvePaymentMeansName(normalized));
    }
}
