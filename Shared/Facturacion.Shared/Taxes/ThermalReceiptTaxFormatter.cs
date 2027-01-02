using Facturacion.Shared.Dian;

namespace Facturacion.Shared.Taxes;

public static class ThermalReceiptTaxFormatter
{
    public static bool IsNominalRate(string? taxCode, decimal perUnitAmount)
    {
        var code = DianTaxCodes.Normalize(taxCode);
        return code is DianTaxCodes.Ibua or DianTaxCodes.IncBolsas || perUnitAmount > 0;
    }

    public static string FormatRateLabel(
        string? taxCode,
        decimal percentage,
        decimal perUnitAmount,
        decimal baseUnitMeasure)
    {
        var code = DianTaxCodes.Normalize(taxCode);
        if (code == DianTaxCodes.Ibua || (IsNominalRate(code, perUnitAmount) && baseUnitMeasure == 100m))
        {
            var amount = perUnitAmount > 0 ? perUnitAmount : percentage;
            return $"${amount:0.##} / 100 ml";
        }

        if (code == DianTaxCodes.IncBolsas || IsNominalRate(code, perUnitAmount))
        {
            var amount = perUnitAmount > 0 ? perUnitAmount : percentage;
            return $"${amount:0.##} / bolsa";
        }

        return $"{percentage:0.##} %";
    }
}
