using System.Text.Json;
using Facturacion.Shared.Events;
using Facturacion.Shared.Messaging;
using Facturacion.Shared.Tenant;
using Kardex.Application.Abstractions;
using Kardex.Application.DTOs;
using Kardex.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Kardex.Infrastructure.Messaging;

public sealed class CreditSaleRequestedConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<CreditSaleRequestedConsumer> _logger;
    private IConnection? _connection;
    private IModel? _channel;

    public CreditSaleRequestedConsumer(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> options,
        ILogger<CreditSaleRequestedConsumer> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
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

        _connection = await RabbitMqConsumerReliability.ConnectWithRetryAsync(
            factory,
            _logger,
            stoppingToken,
            "kardex-credit-sale-consumer");
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(_options.Exchange, ExchangeType.Topic, durable: true);
        _channel.QueueDeclare(_options.Queue, durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind(_options.Queue, _options.Exchange, "sale.credit.requested");

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, args) =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var creditSaleService = scope.ServiceProvider.GetRequiredService<ICreditSaleService>();
                var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>();

                var message = JsonSerializer.Deserialize<CreditSaleRequested>(args.Body.ToArray());
                if (message is not null)
                {
                    message.ApplyTo(tenantContext);
                    var request = new CreateCreditSaleRequest(
                        Enum.Parse<IdentificationType>(message.IdentificationType, true),
                        message.IdentificationNumber,
                        message.Amount,
                        message.SaleId,
                        message.OccurredOn);

                    await creditSaleService.RegisterAsync(request, stoppingToken);
                }

                _channel.BasicAck(args.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error procesando sale.credit.requested");
                if (_channel is not null)
                {
                    RabbitMqConsumerReliability.HandleFailure(_channel, args, _options.Queue, _logger, ex);
                }
            }
        };

        _channel.BasicConsume(_options.Queue, autoAck: false, consumer: consumer);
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
