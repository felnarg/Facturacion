namespace Ventas.Application.Options;

public sealed class TaxOptions
{
    public const string SectionName = "Impuestos";

    public decimal IncbTarifaPorBolsa { get; set; } = 73m;
}
