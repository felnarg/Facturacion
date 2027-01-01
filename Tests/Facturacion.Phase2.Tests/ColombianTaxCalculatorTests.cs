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
    public void CalculateLine_AppliesIncIcuiAndDiscount_WithoutPercentageIbua()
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
            Assert.That(line.Taxes.Any(t => t.Code == DianTaxCodes.Ibua), Is.False);
            Assert.That(line.Taxes.Single(t => t.Code == DianTaxCodes.Icui).Amount, Is.EqualTo(270m));
            Assert.That(DianTaxCodes.Ibua, Is.EqualTo("34"));
            Assert.That(DianTaxCodes.Icui, Is.EqualTo("35"));
            Assert.That(DianTaxCodes.Normalize("10"), Is.EqualTo("34"));
            Assert.That(DianTaxCodes.Normalize("20"), Is.EqualTo("35"));
        });
    }

    [TestCase(0, 0)]
    [TestCase(4.9, 0)]
    [TestCase(5, 42)]
    [TestCase(8.9, 42)]
    [TestCase(9, 73)]
    [TestCase(12, 73)]
    public void ResolveIbuaRatePer100Ml_Uses2027Thresholds(decimal sugar, decimal expectedRate)
    {
        Assert.That(ColombianTaxCalculator.ResolveIbuaRatePer100Ml(sugar), Is.EqualTo(expectedRate));
    }

    [Test]
    public void CalculateIbua_UsesVolumeAndQuantity()
    {
        var ibua = ColombianTaxCalculator.CalculateIbua(350m, 10m, 2);

        Assert.Multiple(() =>
        {
            Assert.That(ibua.Code, Is.EqualTo("34"));
            Assert.That(ibua.Rate, Is.EqualTo(73m));
            Assert.That(ibua.PerUnitAmount, Is.EqualTo(73m));
            Assert.That(ibua.BaseUnitMeasure, Is.EqualTo(100m));
            Assert.That(ibua.UnitCode, Is.EqualTo("MLT"));
            Assert.That(ibua.BaseAmount, Is.EqualTo(700m));
            Assert.That(ibua.Amount, Is.EqualTo(511m));
        });
    }

    [Test]
    public void CalculateLine_ZeroVolumeKeepsIbuaAtZero()
    {
        var line = ColombianTaxCalculator.CalculateLine(1000m, 1, 0, 19m, 0, 10m, 0, 0m, 12m);
        Assert.That(line.Taxes.Any(t => t.Code == DianTaxCodes.Ibua), Is.False);
    }

    [Test]
    public void Aggregate_IncludesPlasticBagTaxAtConfiguredRate()
    {
        var line = ColombianTaxCalculator.CalculateLine(1000m, 1, 0, 19m, 0, 0, 0);
        var bags = ColombianTaxCalculator.CalculatePlasticBagTax(2, 73m);
        var totals = ColombianTaxCalculator.Aggregate([line], bags.Amount);

        Assert.Multiple(() =>
        {
            Assert.That(bags.Code, Is.EqualTo("22"));
            Assert.That(bags.Amount, Is.EqualTo(146m));
            Assert.That(bags.PerUnitAmount, Is.EqualTo(73m));
            Assert.That(bags.UnitCode, Is.EqualTo("94"));
            Assert.That(totals.Subtotal, Is.EqualTo(1000m));
            Assert.That(totals.TotalTaxes, Is.EqualTo(336m));
            Assert.That(totals.GrandTotal, Is.EqualTo(1336m));
            Assert.That(ColombianTaxCalculator.DefaultUvtValue, Is.EqualTo(55673m));
        });
    }

    [Test]
    public void AttachPlasticBagTax_AddsIncbOnce()
    {
        var line = ColombianTaxCalculator.CalculateLine(80m, 2, 0, 0m, 0, 0, 0);
        var withBags = ColombianTaxCalculator.AttachPlasticBagTax(line, 73m);
        var again = ColombianTaxCalculator.AttachPlasticBagTax(withBags, 73m);

        Assert.Multiple(() =>
        {
            Assert.That(withBags.Taxes.Count(t => t.Code == "22"), Is.EqualTo(1));
            Assert.That(withBags.Taxes.Single(t => t.Code == "22").Amount, Is.EqualTo(146m));
            Assert.That(again.Taxes.Count(t => t.Code == "22"), Is.EqualTo(1));
            Assert.That(withBags.LineTotal, Is.EqualTo(306m));
        });
    }
}
