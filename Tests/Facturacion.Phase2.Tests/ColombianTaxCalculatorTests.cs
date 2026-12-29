using Facturacion.Shared.Dian;
using Facturacion.Shared.Taxes;
using NUnit.Framework;

namespace Facturacion.Phase2.Tests;

[TestFixture]
public sealed class ColombianTaxCalculatorTests
{
    [TestCase(0)]
    [TestCase(5)]
    [TestCase(19)]
    public void CalculateLine_AppliesIvaRates(decimal ivaRate)
    {
        var line = ColombianTaxCalculator.CalculateLine(1000m, 2, 0, ivaRate, 0, 0, 0);
        var iva = line.Taxes.Single(tax => tax.Code == DianTaxCodes.Iva);

        Assert.Multiple(() =>
        {
            Assert.That(line.Subtotal, Is.EqualTo(2000m));
            Assert.That(iva.Rate, Is.EqualTo(ivaRate));
            Assert.That(iva.Amount, Is.EqualTo(ColombianTaxCalculator.Round(2000m * ivaRate / 100m)));
            Assert.That(line.LineTotal, Is.EqualTo(line.Subtotal + iva.Amount));
        });
    }

    [Test]
    public void CalculateLine_AppliesIncIbuaIcuiAndDiscount()
    {
        var line = ColombianTaxCalculator.CalculateLine(
            unitPrice: 1000m,
            quantity: 2,
            discount: 200m,
            ivaRate: 19m,
            incRate: 8m,
            ibuaRate: 10m,
            icuiRate: 15m);

        Assert.Multiple(() =>
        {
            Assert.That(line.Subtotal, Is.EqualTo(1800m));
            Assert.That(line.Taxes.Single(t => t.Code == DianTaxCodes.Iva).Amount, Is.EqualTo(342m));
            Assert.That(line.Taxes.Single(t => t.Code == DianTaxCodes.Inc).Amount, Is.EqualTo(144m));
            Assert.That(line.Taxes.Single(t => t.Code == DianTaxCodes.Ibua).Amount, Is.EqualTo(180m));
            Assert.That(line.Taxes.Single(t => t.Code == DianTaxCodes.Icui).Amount, Is.EqualTo(270m));
            Assert.That(DianTaxCodes.Ibua, Is.EqualTo("34"));
            Assert.That(DianTaxCodes.Icui, Is.EqualTo("35"));
            Assert.That(DianTaxCodes.Normalize("10"), Is.EqualTo("34"));
            Assert.That(DianTaxCodes.Normalize("20"), Is.EqualTo("35"));
        });
    }

    [Test]
    public void Aggregate_IncludesPlasticBagTaxAt2026Rate()
    {
        var line = ColombianTaxCalculator.CalculateLine(1000m, 1, 0, 19m, 0, 0, 0);
        var bags = ColombianTaxCalculator.CalculatePlasticBagTax(2, 73m);
        var totals = ColombianTaxCalculator.Aggregate([line], bags.Amount);

        Assert.Multiple(() =>
        {
            Assert.That(bags.Code, Is.EqualTo("22"));
            Assert.That(bags.Amount, Is.EqualTo(146m));
            Assert.That(totals.Subtotal, Is.EqualTo(1000m));
            Assert.That(totals.TotalTaxes, Is.EqualTo(336m));
            Assert.That(totals.GrandTotal, Is.EqualTo(1336m));
        });
    }
}
