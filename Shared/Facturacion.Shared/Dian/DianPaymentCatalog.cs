namespace Facturacion.Shared.Dian;

/// <summary>
/// Formas y medios de pago DIAN (tablas 13.3.4.1 y 13.3.4.2).
/// </summary>
public static class DianPaymentCatalog
{
    public const string Contado = "1";
    public const string Credito = "2";

    public const string Efectivo = "10";
    public const string Consignacion = "42";
    public const string TransferenciaDebito = "47";
    public const string TarjetaCredito = "48";
    public const string TarjetaDebito = "49";
    public const string InstrumentoNoDefinido = "1";

    public static string ResolvePaymentForm(string? paymentForm, string? paymentMeans)
    {
        if (string.Equals(paymentForm, Credito, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(paymentForm, "credito", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(paymentMeans, "credito", StringComparison.OrdinalIgnoreCase))
        {
            return Credito;
        }

        return Contado;
    }

    public static string ResolvePaymentMeansCode(string? paymentMeans)
    {
        if (paymentMeans is not { Length: > 0 })
        {
            return Efectivo;
        }

        return paymentMeans.Trim().ToLowerInvariant() switch
        {
            "efectivo" or "10" => Efectivo,
            "datafono" or "tarjeta_debito" or "debito" or "49" => TarjetaDebito,
            "tarjeta_credito" or "48" => TarjetaCredito,
            "transferencia" or "nequi" or "daviplata" or "47" => TransferenciaDebito,
            "consignacion" or "42" => Consignacion,
            "credito" or "1" => InstrumentoNoDefinido,
            _ => Efectivo
        };
    }

    public static string ResolvePaymentMeansName(string? paymentMeans)
    {
        return ResolvePaymentMeansCode(paymentMeans) switch
        {
            TarjetaDebito => "Tarjeta Débito",
            TarjetaCredito => "Tarjeta Crédito",
            TransferenciaDebito => "Transferencia / Nequi / Daviplata",
            Consignacion => "Consignación bancaria",
            InstrumentoNoDefinido => "Crédito",
            _ => "Efectivo"
        };
    }
}
