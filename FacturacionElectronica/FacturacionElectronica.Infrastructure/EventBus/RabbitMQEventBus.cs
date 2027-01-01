using Facturacion.Shared.Events;
using Facturacion.Shared.Tenant;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace FacturacionElectronica.Infrastructure.EventBus
{
    public interface IEventBus
    {
        void Publish(string eventName, object eventData);
        void Subscribe(string eventName, Action<string> handler);
        bool IsConsuming { get; }
        void Dispose();
    }

    public class RabbitMQEventBus : IEventBus, IDisposable
    {
        private readonly string _hostName;
        private readonly string _userName;
        private readonly string _password;
        private readonly string _exchangeName;
        private readonly string _queueName;
        private readonly Dictionary<string, List<Action<string>>> _handlers = new();
        private readonly ITenantContext? _tenantContext;
        private readonly object _sync = new();
        private readonly Lazy<IConnection> _connection;
        private IModel? _publishChannel;
        private IModel? _consumeChannel;
        private bool _consuming;
        private bool _disposed;

        public RabbitMQEventBus(
            string hostName,
            string userName,
            string password,
            string exchangeName,
            string queueName,
            ITenantContext? tenantContext = null)
        {
            _hostName = hostName;
            _userName = userName;
            _password = password;
            _exchangeName = exchangeName;
            _queueName = queueName;
            _tenantContext = tenantContext;
            _connection = new Lazy<IConnection>(CreateConnection);
        }

        public bool IsConsuming => _consuming;

        public void Publish(string eventName, object eventData)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            var payload = _tenantContext is null ? eventData : EventTenantEnricher.Enrich(eventData, _tenantContext);
            var message = JsonSerializer.Serialize(payload, payload.GetType());
            var body = Encoding.UTF8.GetBytes(message);

            lock (_sync)
            {
                EnsurePublishChannel();
                _publishChannel!.BasicPublish(
                    exchange: _exchangeName,
                    routingKey: eventName,
                    basicProperties: null,
                    body: body);
            }
        }

        public void Subscribe(string eventName, Action<string> handler)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (eventName is not { Length: > 0 } || handler is null)
            {
                throw new ArgumentException("La suscripción requiere un evento y un handler válidos.");
            }

            lock (_sync)
            {
                if (!_handlers.ContainsKey(eventName))
                {
                    _handlers[eventName] = new List<Action<string>>();
                }

                _handlers[eventName].Add(handler);
                EnsureConsumerStarted();
            }
        }

        private void EnsurePublishChannel()
        {
            if (_publishChannel is { IsOpen: true })
            {
                return;
            }

            _publishChannel = _connection.Value.CreateModel();
            _publishChannel.ExchangeDeclare(
                exchange: _exchangeName,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false);
        }

        private void EnsureConsumerStarted()
        {
            if (_consuming)
            {
                return;
            }

            _consumeChannel = _connection.Value.CreateModel();
            _consumeChannel.ExchangeDeclare(
                exchange: _exchangeName,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false);
            _consumeChannel.QueueDeclare(
                queue: _queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null);
            _consumeChannel.QueueBind(
                queue: _queueName,
                exchange: _exchangeName,
                routingKey: "#");

            var consumer = new EventingBasicConsumer(_consumeChannel);
            consumer.Received += (_, ea) =>
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                var eventName = ea.RoutingKey;

                ProcessEvent(eventName, message);

                _consumeChannel.BasicAck(ea.DeliveryTag, multiple: false);
            };

            _consumeChannel.BasicConsume(
                queue: _queueName,
                autoAck: false,
                consumer: consumer);

            _consuming = true;
        }

        private void ProcessEvent(string eventName, string message)
        {
            if (_handlers.ContainsKey(eventName))
            {
                foreach (var handler in _handlers[eventName])
                {
                    try
                    {
                        handler(message);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error processing event {eventName}: {ex.Message}");
                    }
                }
            }
        }

        private IConnection CreateConnection()
        {
            var factory = new ConnectionFactory
            {
                HostName = _hostName,
                UserName = _userName,
                Password = _password,
                DispatchConsumersAsync = false
            };

            return factory.CreateConnection();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _consumeChannel?.Close();
            _publishChannel?.Close();
            _consumeChannel?.Dispose();
            _publishChannel?.Dispose();

            if (_connection.IsValueCreated)
            {
                _connection.Value.Close();
                _connection.Value.Dispose();
            }

            _consuming = false;
            _disposed = true;
        }
    }
}
