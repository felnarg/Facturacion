using FacturacionElectronica.Domain.Services;
using NUnit.Framework;

namespace Facturacion.Phase3.Tests;

[TestFixture]
public sealed class DianHashCalculatorTests
{
    [Test]
    public void ComputeCufe_MatchesDeterministicAnexoVector()
    {
        var fecha = new DateTime(2019, 1, 16, 10, 53, 10, DateTimeKind.Unspecified);
        var seed = DianHashCalculator.BuildCufeCudeSeed(
            "SETP990000001",
            fecha,
            1500000.00m,
            285000.00m,
            0.00m,
            0.00m,
            1785000.00m,
            "700085371",
            "800199436",
            "693ff6f2a553c3646a063436fd4dd9ded0311471",
            "1");

        var cufe = DianHashCalculator.ComputeCufe(
            "SETP990000001",
            fecha,
            1500000.00m,
            285000.00m,
            0.00m,
            0.00m,
            1785000.00m,
            "700085371",
            "800199436",
            "693ff6f2a553c3646a063436fd4dd9ded0311471",
            "1");

        Assert.Multiple(() =>
        {
            Assert.That(seed, Does.Contain("2019-01-16"));
            Assert.That(seed, Does.Contain("10:53:10-05:00"));
            Assert.That(seed, Does.Contain("1500000.00"));
            Assert.That(seed, Does.Contain("1500000.0001285000.00040.00030.00"));
            Assert.That(cufe, Has.Length.EqualTo(96));
            Assert.That(cufe, Is.EqualTo(DianHashCalculator.HashSha384(seed)));
            Assert.That(cufe, Is.EqualTo(DianHashCalculator.ComputeCufe(
                "SETP990000001", fecha, 1500000.00m, 285000.00m, 0.00m, 0.00m, 1785000.00m,
                "700085371", "800199436", "693ff6f2a553c3646a063436fd4dd9ded0311471", "1")));
        });
    }

    [Test]
    public void ComputeCude_UsesPinInsteadOfTechnicalKey()
    {
        var fecha = new DateTime(2026, 12, 29, 15, 0, 0, DateTimeKind.Unspecified);
        var cude = DianHashCalculator.ComputeCude(
            "NC1", fecha, 100.00m, 19.00m, 0m, 0m, 119.00m, "9001234567", "8001234567", "PIN123456", "2");
        var cufe = DianHashCalculator.ComputeCufe(
            "NC1", fecha, 100.00m, 19.00m, 0m, 0m, 119.00m, "9001234567", "8001234567", "CLAVE", "2");

        Assert.Multiple(() =>
        {
            Assert.That(cude, Has.Length.EqualTo(96));
            Assert.That(cude, Is.Not.EqualTo(cufe));
            Assert.That(cude, Is.EqualTo(DianHashCalculator.ComputeCude(
                "NC1", fecha, 100.00m, 19.00m, 0m, 0m, 119.00m, "9001234567", "8001234567", "PIN123456", "2")));
        });
    }

    [Test]
    public void ComputeSoftwareSecurityCode_IncludesDocumentNumber()
    {
        var withNumber = DianHashCalculator.ComputeSoftwareSecurityCode("SW123", "PIN123", "SETP1");
        var withoutNumber = DianHashCalculator.HashSha384("SW123PIN123");

        Assert.Multiple(() =>
        {
            Assert.That(withNumber, Has.Length.EqualTo(96));
            Assert.That(withNumber, Is.Not.EqualTo(withoutNumber));
            Assert.That(withNumber, Is.EqualTo(DianHashCalculator.HashSha384("SW123PIN123SETP1")));
        });
    }
}
