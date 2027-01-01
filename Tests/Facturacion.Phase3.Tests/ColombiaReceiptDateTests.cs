using System.Text.Json;
using Facturacion.Shared.Serialization;
using Facturacion.Shared.Time;
using NUnit.Framework;

namespace Facturacion.Phase3.Tests;

[TestFixture]
public sealed class ColombiaReceiptDateTests
{
    [Test]
    public void FromUtc_ConvertsTirillaInstantToColombiaAfternoon()
    {
        var utc = new DateTime(2027, 1, 1, 20, 37, 0, DateTimeKind.Utc);
        var unspecifiedUtcClock = new DateTime(2027, 1, 1, 20, 37, 0, DateTimeKind.Unspecified);

        var fromUtc = ColombiaTime.FromUtc(utc);
        var fromUnspecified = ColombiaTime.FromUtc(unspecifiedUtcClock);

        Assert.Multiple(() =>
        {
            Assert.That(fromUtc.Hour, Is.EqualTo(15));
            Assert.That(fromUtc.Minute, Is.EqualTo(37));
            Assert.That(fromUtc.Offset, Is.EqualTo(TimeSpan.FromHours(-5)));
            Assert.That(fromUnspecified.Hour, Is.EqualTo(15));
            Assert.That(fromUnspecified.Minute, Is.EqualTo(37));
        });
    }

    [Test]
    public void UtcDateTimeJsonConverter_WritesUnspecifiedClockAsUtcAndReadsMissingOffsetAsUtc()
    {
        var options = new JsonSerializerOptions();
        options.Converters.Add(new UtcDateTimeJsonConverter());
        options.Converters.Add(new UtcNullableDateTimeJsonConverter());

        var unspecified = new DateTime(2027, 1, 1, 20, 37, 0, DateTimeKind.Unspecified);
        var json = JsonSerializer.Serialize(new ReceiptFecha { FechaEmision = unspecified }, options);
        var parsedMissingOffset = JsonSerializer.Deserialize<ReceiptFecha>(
            """{"FechaEmision":"2027-01-01T20:37:00"}""",
            options);
        var parsedWithZ = JsonSerializer.Deserialize<ReceiptFecha>(
            """{"FechaEmision":"2027-01-01T20:37:00Z"}""",
            options);

        Assert.Multiple(() =>
        {
            Assert.That(json, Does.Contain("2027-01-01T20:37:00"));
            Assert.That(json, Does.Contain("Z"));
            Assert.That(parsedMissingOffset, Is.Not.Null);
            Assert.That(parsedMissingOffset!.FechaEmision.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(parsedMissingOffset.FechaEmision.Hour, Is.EqualTo(20));
            Assert.That(parsedWithZ!.FechaEmision, Is.EqualTo(new DateTime(2027, 1, 1, 20, 37, 0, DateTimeKind.Utc)));
            Assert.That(ColombiaTime.FromUtc(parsedMissingOffset.FechaEmision).Hour, Is.EqualTo(15));
        });
    }

    private sealed class ReceiptFecha
    {
        public DateTime FechaEmision { get; set; }
    }
}
