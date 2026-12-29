using System.Text.Json;
using Catalogo.Application.Abstractions;
using Facturacion.Shared.Events;
using Facturacion.Shared.Tenant;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Catalogo.Infrastructure.Messaging;

public sealed class RabbitMqEventBus : IEventBus, IDisposable
{
    private readonly RabbitMqOptions _options;
    private readonly ITenantContext _tenantContext;
    private readonly Lazy<IConnection> _connection;
    private bool _disposed;

    public RabbitMqEventBus(IOptions<RabbitMqOptions> options, ITenantContext tenantContext)
    {
        _options = options.Value;
        _tenantContext = tenantContext;
        _connection = new Lazy<IConnection>(CreateConnection);
    }

    public Task PublishAsync<T>(T @event, string routingKey, CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(RabbitMqEventBus));
        }

        using var channel = _connection.Value.CreateModel();
        channel.ExchangeDeclare(_options.Exchange, ExchangeType.Topic, durable: true);

        var payload = EventTenantEnricher.Enrich(@event!, _tenantContext);
        var body = JsonSerializer.SerializeToUtf8Bytes(payload, payload.GetType());
        var properties = channel.CreateBasicProperties();
        properties.ContentType = "application/json";
        properties.DeliveryMode = 2;

        channel.BasicPublish(
            exchange: _options.Exchange,
            routingKey: routingKey,
            basicProperties: properties,
            body: body);

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        if (_connection.IsValueCreated)
        {
            _connection.Value.Dispose();
        }

        _disposed = true;
    }

    private IConnection CreateConnection()
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            DispatchConsumersAsync = true
        };

        return factory.CreateConnection();
    }
}
