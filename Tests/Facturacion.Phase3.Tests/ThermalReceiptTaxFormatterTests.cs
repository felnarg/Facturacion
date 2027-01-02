using Facturacion.Shared.Taxes;
using NUnit.Framework;

namespace Facturacion.Phase3.Tests;

[TestFixture]
public sealed class ThermalReceiptTaxFormatterTests
{
    [Test]
    public void FormatRateLabel_UsesUnitLabelsForIbuaAndIncb()
    {
        var ibua = ThermalReceiptTaxFormatter.FormatRateLabel("34", 0, 73, 100);
        var incb = ThermalReceiptTaxFormatter.FormatRateLabel("22", 0, 73, 1);
        var iva = ThermalReceiptTaxFormatter.FormatRateLabel("01", 19, 0, 0);

        Assert.Multiple(() =>
        {
            Assert.That(ibua, Is.EqualTo("$73 / 100 ml"));
            Assert.That(incb, Is.EqualTo("$73 / bolsa"));
            Assert.That(iva, Is.EqualTo("19 %"));
            Assert.That(ThermalReceiptTaxFormatter.IsNominalRate("34", 73), Is.True);
        });
    }
}
