namespace Facturacion.Shared.Sales;

public static class SalePriceTier
{
    public const string Detal = "detal";
    public const string Mayor = "mayor";
    public const string Especial = "especial";

    public static string Normalize(string? value)
    {
        if (string.Equals(value, Mayor, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "Mayor", StringComparison.OrdinalIgnoreCase))
        {
            return Mayor;
        }

        if (string.Equals(value, Especial, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "Especial", StringComparison.OrdinalIgnoreCase))
        {
            return Especial;
        }

        return Detal;
    }

    public static bool IsSupervised(string? value)
    {
        var normalized = Normalize(value);
        return normalized is Mayor or Especial;
    }
}
