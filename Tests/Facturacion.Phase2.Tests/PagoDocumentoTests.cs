using FacturacionElectronica.Domain.Entities;
using FacturacionElectronica.Domain.ValueObjects;
using NUnit.Framework;

namespace Facturacion.Phase2.Tests;

[TestFixture]
public sealed class PagoDocumentoTests
{
    [Test]
    public void Constructor_InitializesObservacionesAsEmptyString()
    {
        var pago = CreatePago();

        Assert.That(pago.Observaciones, Is.EqualTo(string.Empty));
        Assert.That(pago.Observaciones, Is.Not.Null);
    }

    [Test]
    public void ActualizarObservaciones_Null_CoalescesToEmptyString()
    {
        var pago = CreatePago();

        pago.ActualizarObservaciones(null);

        Assert.Multiple(() =>
        {
            Assert.That(pago.Observaciones, Is.EqualTo(string.Empty));
            Assert.That(pago.Observaciones, Is.Not.Null);
        });
    }

    [Test]
    public void ActualizarObservaciones_Value_PersistsText()
    {
        var pago = CreatePago();

        pago.ActualizarObservaciones("Pago contraentrega");

        Assert.That(pago.Observaciones, Is.EqualTo("Pago contraentrega"));
    }

    private static PagoDocumento CreatePago()
    {
        return new PagoDocumento(
            "Efectivo",
            new ValorMonetario(1500m),
            DateTime.UtcNow,
            "SALE-001",
            Guid.NewGuid());
    }
}
