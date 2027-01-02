using Facturacion.Shared.Events;
using Facturacion.Shared.Messaging;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace Notificaciones.Infrastructure.EventBus;

/// <summary>
/// Suscribe a la cola de RabbitMQ "notificaciones.events" y despacha los
/// mensajes al handler correspondiente.
/// </summary>
public sealed class RabbitMQConsumer : IDisposable
{
    public const string FacturaTransmitidaRoutingKey = "factura.transmitida.dian";
    public const string NegativeStockRoutingKey = "inventory.negative-stock";

    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly string _queueName;
    private readonly string _exchangeName;
    private readonly ILogger<RabbitMQConsumer> _logger;

    private RabbitMQConsumer(
        IConnection connection,
        string exchangeName,
        string queueName,
        ILogger<RabbitMQConsumer> logger)
    {
        _connection = connection;
        _exchangeName = exchangeName;
        _queueName = queueName;
        _logger = logger;
        _channel = _connection.CreateModel();

        _channel.ExchangeDeclare(exchange: _exchangeName, type: ExchangeType.Topic, durable: true);
        _channel.QueueDeclare(
            queue: _queueName,
            durable: true,
            exclusive: false,
            autoDelete: false);
        _channel.QueueBind(_queueName, _exchangeName, FacturaTransmitidaRoutingKey);
        _channel.QueueBind(_queueName, _exchangeName, NegativeStockRoutingKey);
        _channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        _logger.LogInformation(
            "[RabbitMQ] Consumer inicializado. Exchange={Exchange}, Queue={Queue}",
            _exchangeName,
            _queueName);
    }

    public static async Task<RabbitMQConsumer> ConnectAsync(
        string hostName,
        string userName,
        string password,
        string exchangeName,
        string queueName,
        ILogger<RabbitMQConsumer> logger,
        CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = hostName,
            UserName = userName,
            Password = password,
            DispatchConsumersAsync = true
        };

        var connection = await RabbitMqConsumerReliability.ConnectWithRetryAsync(
            factory,
            logger,
            cancellationToken,
            "notificaciones-consumer");

        return new RabbitMQConsumer(connection, exchangeName, queueName, logger);
    }

    public void StartConsuming(
        Func<FacturaTransmitidaDian, Task> facturaHandler,
        Func<NegativeStockDetected, Task> negativeStockHandler)
    {
        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (_, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            _logger.LogInformation("[RabbitMQ] Mensaje recibido. RoutingKey={Key}", ea.RoutingKey);

            try
            {
                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                switch (ea.RoutingKey)
                {
                    case FacturaTransmitidaRoutingKey:
                    {
                        var evento = JsonSerializer.Deserialize<FacturaTransmitidaDian>(message, options);
                        if (evento is null)
                        {
                            _logger.LogError("[RabbitMQ] No se pudo deserializar factura.transmitida.dian");
                            _channel.BasicNack(ea.DeliveryTag, false, requeue: false);
                            return;
                        }

                        await facturaHandler(evento);
                        break;
                    }
                    case NegativeStockRoutingKey:
                    {
                        var evento = JsonSerializer.Deserialize<NegativeStockDetected>(message, options);
                        if (evento is null)
                        {
                            _logger.LogError("[RabbitMQ] No se pudo deserializar inventory.negative-stock");
                            _channel.BasicNack(ea.DeliveryTag, false, requeue: false);
                            return;
                        }

                        await negativeStockHandler(evento);
                        break;
                    }
                    default:
                        _logger.LogWarning("[RabbitMQ] RoutingKey no soportado: {Key}", ea.RoutingKey);
                        break;
                }

                _channel.BasicAck(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[RabbitMQ] Error procesando mensaje.");
                RabbitMqConsumerReliability.HandleFailure(_channel, ea, _queueName, _logger, ex);
            }
        };

        _channel.BasicConsume(queue: _queueName, autoAck: false, consumer: consumer);
        _logger.LogInformation("[RabbitMQ] Consumidor activo en queue={Queue}", _queueName);
    }

    public void Dispose()
    {
        _channel?.Close();
        _connection?.Close();
    }
}
