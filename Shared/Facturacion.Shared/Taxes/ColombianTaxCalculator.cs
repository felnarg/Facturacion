using Facturacion.Shared.Dian;

namespace Facturacion.Shared.Taxes;

public sealed record TaxLineCalculation(
    string Code,
    string Name,
    decimal Rate,
    decimal BaseAmount,
    decimal Amount,
    decimal PerUnitAmount = 0m,
    decimal BaseUnitMeasure = 0m,
    string? UnitCode = null);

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
    public const decimal DefaultUvtValue = 55673m;
    public const decimal DefaultIbuaLowRatePer100Ml = 42m;
    public const decimal DefaultIbuaHighRatePer100Ml = 73m;
    public const decimal IbuaLowSugarThreshold = 5m;
    public const decimal IbuaHighSugarThreshold = 9m;
    public const decimal IbuaBaseUnitMeasureMl = 100m;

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

    public static decimal ResolveIbuaRatePer100Ml(
        decimal sugarGramsPer100Ml,
        decimal lowRatePer100Ml = DefaultIbuaLowRatePer100Ml,
        decimal highRatePer100Ml = DefaultIbuaHighRatePer100Ml)
    {
        if (sugarGramsPer100Ml < IbuaLowSugarThreshold)
        {
            return 0m;
        }

        if (sugarGramsPer100Ml < IbuaHighSugarThreshold)
        {
            return lowRatePer100Ml;
        }

        return highRatePer100Ml;
    }

    public static TaxLineCalculation CalculateIbua(
        decimal volumeMl,
        decimal sugarGramsPer100Ml,
        decimal quantity,
        decimal lowRatePer100Ml = DefaultIbuaLowRatePer100Ml,
        decimal highRatePer100Ml = DefaultIbuaHighRatePer100Ml)
    {
        if (volumeMl < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(volumeMl), "El volumen no puede ser negativo.");
        }

        if (sugarGramsPer100Ml < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sugarGramsPer100Ml), "Los gramos de azúcar no pueden ser negativos.");
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "La cantidad debe ser mayor a cero.");
        }

        var rate = ResolveIbuaRatePer100Ml(sugarGramsPer100Ml, lowRatePer100Ml, highRatePer100Ml);
        var totalMl = Round(volumeMl * quantity);
        var amount = rate == 0m || volumeMl == 0m
            ? 0m
            : Round((totalMl / IbuaBaseUnitMeasureMl) * rate);

        return new TaxLineCalculation(
            DianTaxCodes.Ibua,
            DianTaxCodes.IbuaNombre,
            rate,
            totalMl,
            amount,
            rate,
            IbuaBaseUnitMeasureMl,
            "MLT");
    }

    public static SaleLineCalculation CalculateLine(
        decimal unitPrice,
        decimal quantity,
        decimal discount,
        decimal ivaRate,
        decimal incRate,
        decimal ibuaRate,
        decimal icuiRate,
        decimal volumeMl = 0m,
        decimal sugarGramsPer100Ml = 0m,
        decimal ibuaLowRatePer100Ml = DefaultIbuaLowRatePer100Ml,
        decimal ibuaHighRatePer100Ml = DefaultIbuaHighRatePer100Ml)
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

        var ibua = CalculateIbua(volumeMl, sugarGramsPer100Ml, quantity, ibuaLowRatePer100Ml, ibuaHighRatePer100Ml);
        if (ibua.Amount > 0)
        {
            taxes.Add(ibua);
        }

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
            amount,
            ratePerBag,
            1m,
            "94");
    }

    public static SaleLineCalculation AttachPlasticBagTax(
        SaleLineCalculation line,
        decimal ratePerBag = DefaultIncbRatePerBag)
    {
        if (line.Taxes.Any(tax => tax.Code == DianTaxCodes.IncBolsas))
        {
            return line;
        }

        var bagCount = (int)decimal.Truncate(line.Quantity);
        var bagTax = CalculatePlasticBagTax(bagCount, ratePerBag);
        var taxes = line.Taxes.Concat([bagTax]).ToList();
        var totalTaxes = Round(taxes.Sum(tax => tax.Amount));
        return line with
        {
            Taxes = taxes,
            TotalTaxes = totalTaxes,
            LineTotal = Round(line.Subtotal + totalTaxes)
        };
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
