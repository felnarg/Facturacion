using System.Text.Json;
using Facturacion.Shared.Events;
using Facturacion.Shared.Messaging;
using Facturacion.Shared.Tenant;
using FacturacionElectronica.Application.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FacturacionElectronica.Infrastructure.EventBus;

public sealed class SaleCompletedConsumer : BackgroundService
{
    public const string EventsQueueName = "facturacion.electronica.events";
    public const string SaleCompletedRoutingKey = "sale.completed";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SaleCompletedConsumer> _logger;
    private IConnection? _connection;
    private IModel? _channel;

    public SaleCompletedConsumer(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<SaleCompletedConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var userName = _configuration["RabbitMQ:UserName"];
        var password = _configuration["RabbitMQ:Password"];
        if (userName is not { Length: > 0 } || password is not { Length: > 0 })
        {
            throw new InvalidOperationException("RabbitMQ:UserName y RabbitMQ:Password son obligatorios.");
        }

        var exchange = _configuration["RabbitMQ:Exchange"] ?? "facturacion.events";
        var queue = _configuration["RabbitMQ:Queue"] ?? EventsQueueName;

        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:HostName"] ?? "rabbitmq",
            UserName = userName,
            Password = password,
            DispatchConsumersAsync = true
        };

        _connection = await RabbitMqConsumerReliability.ConnectWithRetryAsync(
            factory,
            _logger,
            stoppingToken,
            "facturacion-electronica-consumer");
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true);
        _channel.QueueDeclare(queue, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(queue, exchange, SaleCompletedRoutingKey);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, args) =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();
                var service = scope.ServiceProvider.GetRequiredService<ISaleCompletedDocumentService>();
                var message = ParseSaleCompleted(args.Body.ToArray());
                if (message is { SaleId: var saleId } && saleId != Guid.Empty)
                {
                    message.ApplyTo(tenantContext);
                    await service.CreateFromSaleAsync(message, stoppingToken);
                }

                _channel.BasicAck(args.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error procesando sale.completed en Facturación Electrónica");
                RabbitMqConsumerReliability.HandleFailure(_channel, args, queue, _logger, ex);
            }
        };

        _channel.BasicConsume(queue, autoAck: false, consumer: consumer);
    }

    public static SaleCompleted? ParseSaleCompleted(ReadOnlySpan<byte> body)
    {
        var message = JsonSerializer.Deserialize<SaleCompleted>(body);
        return message is { SaleId: var saleId } && saleId != Guid.Empty ? message : null;
    }

    public override void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
