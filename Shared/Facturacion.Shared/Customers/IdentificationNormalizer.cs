namespace Facturacion.Shared.Customers;

public static class IdentificationNormalizer
{
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var trimmed = value.Trim();
        var withoutSeparators = trimmed
            .Replace(".", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace(",", string.Empty, StringComparison.Ordinal);

        var dashIndex = withoutSeparators.LastIndexOf('-');
        if (dashIndex > 0 && dashIndex < withoutSeparators.Length - 1)
        {
            var suffix = withoutSeparators[(dashIndex + 1)..];
            if (suffix.Length == 1 && char.IsDigit(suffix[0]))
            {
                withoutSeparators = withoutSeparators[..dashIndex];
            }
        }

        return withoutSeparators;
    }

    public static bool ExactEquals(string? left, string? right)
    {
        var normalizedLeft = Normalize(left);
        var normalizedRight = Normalize(right);
        return normalizedLeft.Length > 0 &&
               string.Equals(normalizedLeft, normalizedRight, StringComparison.OrdinalIgnoreCase);
    }
}
