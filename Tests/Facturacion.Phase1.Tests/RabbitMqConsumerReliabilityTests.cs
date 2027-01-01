using Facturacion.Shared.Messaging;
using NUnit.Framework;

namespace Facturacion.Phase1.Tests;

[TestFixture]
public sealed class RabbitMqConsumerReliabilityTests
{
    [Test]
    public void ReadRetryCount_WithoutProperties_ReturnsZero()
    {
        Assert.That(RabbitMqConsumerReliability.ReadRetryCount(null), Is.EqualTo(0));
    }
}
