namespace Facturacion.Shared.Dian;

/// <summary>
/// Catálogo DIAN de tributos (tabla 13.2.2) usado por Ventas y Facturación Electrónica.
/// </summary>
public static class DianTaxCodes
{
    public const string Iva = "01";
    public const string Inc = "04";
    public const string IncBolsas = "22";
    public const string Ibua = "34";
    public const string Icui = "35";

    public const string IvaNombre = "IVA";
    public const string IncNombre = "INC";
    public const string IncBolsasNombre = "INCB";
    public const string IbuaNombre = "IBUA";
    public const string IcuiNombre = "ICUI";

    public static string Normalize(string? code)
    {
        if (code is not { Length: > 0 })
        {
            return string.Empty;
        }

        return code.Trim() switch
        {
            "10" => Ibua,
            "20" => Icui,
            var value => value
        };
    }
}
