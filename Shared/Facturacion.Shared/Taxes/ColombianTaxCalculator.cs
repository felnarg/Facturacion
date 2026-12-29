using Facturacion.Shared.Dian;

namespace Facturacion.Shared.Taxes;

public sealed record TaxLineCalculation(
    string Code,
    string Name,
    decimal Rate,
    decimal BaseAmount,
    decimal Amount);

public sealed record SaleLineCalculation(
    decimal UnitPrice,
    decimal Quantity,
    decimal Discount,
    decimal Subtotal,
    IReadOnlyList<TaxLineCalculation> Taxes,
    decimal TotalTaxes,
    decimal LineTotal);

public sealed record SaleTotalsCalculation(
    decimal Subtotal,
    decimal TotalDiscount,
    decimal TotalTaxes,
    decimal GrandTotal);

public static class ColombianTaxCalculator
{
    public const decimal DefaultIncbRatePerBag = 73m;

    public static decimal ResolveMargin(
        string? saleType,
        decimal retailMargin,
        decimal wholesaleMargin,
        decimal specialMargin)
    {
        if (string.Equals(saleType, "mayor", StringComparison.OrdinalIgnoreCase) && wholesaleMargin > 0)
        {
            return wholesaleMargin;
        }

        if (string.Equals(saleType, "especial", StringComparison.OrdinalIgnoreCase) && specialMargin > 0)
        {
            return specialMargin;
        }

        return retailMargin;
    }

    public static decimal CalculateUnitPrice(decimal cost, decimal marginPercentage)
    {
        return Round(cost * (1 + (marginPercentage / 100m)));
    }

    public static SaleLineCalculation CalculateLine(
        decimal unitPrice,
        decimal quantity,
        decimal discount,
        decimal ivaRate,
        decimal incRate,
        decimal ibuaRate,
        decimal icuiRate)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "La cantidad debe ser mayor a cero.");
        }

        if (unitPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "El precio unitario no puede ser negativo.");
        }

        if (discount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(discount), "El descuento no puede ser negativo.");
        }

        var gross = Round(unitPrice * quantity);
        if (discount > gross)
        {
            throw new ArgumentOutOfRangeException(nameof(discount), "El descuento no puede superar el valor bruto de la línea.");
        }

        var subtotal = Round(gross - discount);
        var taxes = new List<TaxLineCalculation>();

        AddPercentageTax(taxes, DianTaxCodes.Iva, DianTaxCodes.IvaNombre, ivaRate, subtotal);
        AddPercentageTax(taxes, DianTaxCodes.Inc, DianTaxCodes.IncNombre, incRate, subtotal);
        AddPercentageTax(taxes, DianTaxCodes.Ibua, DianTaxCodes.IbuaNombre, ibuaRate, subtotal);
        AddPercentageTax(taxes, DianTaxCodes.Icui, DianTaxCodes.IcuiNombre, icuiRate, subtotal);

        var totalTaxes = Round(taxes.Sum(tax => tax.Amount));
        return new SaleLineCalculation(
            unitPrice,
            quantity,
            discount,
            subtotal,
            taxes,
            totalTaxes,
            Round(subtotal + totalTaxes));
    }

    public static TaxLineCalculation CalculatePlasticBagTax(int bagCount, decimal ratePerBag = DefaultIncbRatePerBag)
    {
        if (bagCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bagCount), "La cantidad de bolsas no puede ser negativa.");
        }

        if (ratePerBag < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ratePerBag), "La tarifa de bolsa no puede ser negativa.");
        }

        var amount = Round(bagCount * ratePerBag);
        return new TaxLineCalculation(
            DianTaxCodes.IncBolsas,
            DianTaxCodes.IncBolsasNombre,
            ratePerBag,
            bagCount,
            amount);
    }

    public static SaleTotalsCalculation Aggregate(
        IEnumerable<SaleLineCalculation> lines,
        decimal plasticBagTax = 0m)
    {
        var materialized = lines.ToList();
        var subtotal = Round(materialized.Sum(line => line.Subtotal));
        var discount = Round(materialized.Sum(line => line.Discount));
        var taxes = Round(materialized.Sum(line => line.TotalTaxes) + plasticBagTax);
        return new SaleTotalsCalculation(subtotal, discount, taxes, Round(subtotal + taxes));
    }

    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static void AddPercentageTax(
        ICollection<TaxLineCalculation> taxes,
        string code,
        string name,
        decimal rate,
        decimal baseAmount)
    {
        if (rate < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rate), "La tarifa de impuesto no puede ser negativa.");
        }

        if (rate == 0 && code != DianTaxCodes.Iva)
        {
            return;
        }

        taxes.Add(new TaxLineCalculation(code, name, rate, baseAmount, Round(baseAmount * (rate / 100m))));
    }
}
