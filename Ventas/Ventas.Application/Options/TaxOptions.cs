namespace Ventas.Application.Options;

public sealed class TaxOptions
{
    public const string SectionName = "Impuestos";

    public decimal IncbTarifaPorBolsa { get; set; } = 73m;
    public decimal UvtValue { get; set; } = 55673m;
    public decimal IbuaLowRatePer100Ml { get; set; } = 42m;
    public decimal IbuaHighRatePer100Ml { get; set; } = 73m;
    public bool IssuerIsIvaResponsible { get; set; } = true;
}
