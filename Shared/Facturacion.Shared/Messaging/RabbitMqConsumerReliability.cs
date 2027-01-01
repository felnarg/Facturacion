using System.Net.Sockets;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace Facturacion.Shared.Messaging;

public static class RabbitMqConsumerReliability
{
    public const int DefaultMaxConnectAttempts = 12;
    public const int DefaultMaxRetries = 3;
    public const string RetryCountHeader = "x-retry-count";

    public static async Task<IConnection> ConnectWithRetryAsync(
        ConnectionFactory factory,
        ILogger logger,
        CancellationToken cancellationToken,
        string? clientProvidedName = null,
        int maxAttempts = DefaultMaxConnectAttempts)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(logger);

        Exception? lastError = null;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var connection = clientProvidedName is { Length: > 0 }
                    ? factory.CreateConnection(clientProvidedName)
                    : factory.CreateConnection();
                logger.LogInformation(
                    "Conexión RabbitMQ establecida en el intento {Attempt}/{MaxAttempts}.",
                    attempt,
                    maxAttempts);
                return connection;
            }
            catch (Exception ex) when (IsTransientConnectionFailure(ex) && attempt < maxAttempts)
            {
                lastError = ex;
                var delaySeconds = Math.Min(30d, Math.Pow(2, attempt - 1));
                logger.LogWarning(
                    ex,
                    "RabbitMQ no disponible (intento {Attempt}/{MaxAttempts}). Reintentando en {DelaySeconds}s.",
                    attempt,
                    maxAttempts,
                    delaySeconds);
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), cancellationToken);
            }
        }

        throw new InvalidOperationException(
            "No se pudo conectar a RabbitMQ tras los reintentos de arranque.",
            lastError);
    }

    public static void HandleFailure(
        IModel channel,
        BasicDeliverEventArgs args,
        string queueName,
        ILogger logger,
        Exception exception,
        int maxRetries = DefaultMaxRetries)
    {
        ArgumentNullException.ThrowIfNull(channel);
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);

        var retryCount = ReadRetryCount(args.BasicProperties);
        if (retryCount < maxRetries)
        {
            var properties = channel.CreateBasicProperties();
            CopyProperties(args.BasicProperties, properties);
            properties.Headers ??= new Dictionary<string, object>();
            properties.Headers[RetryCountHeader] = retryCount + 1;
            properties.Persistent = true;

            channel.BasicPublish(
                exchange: string.Empty,
                routingKey: queueName,
                basicProperties: properties,
                body: args.Body);
            channel.BasicAck(args.DeliveryTag, multiple: false);
            logger.LogWarning(
                exception,
                "Error procesando mensaje de {Queue}. Reintento {Retry}/{MaxRetries}.",
                queueName,
                retryCount + 1,
                maxRetries);
            return;
        }

        logger.LogError(
            exception,
            "Mensaje veneno en {Queue} tras {MaxRetries} reintentos. Se descarta sin reencolar.",
            queueName,
            maxRetries);
        channel.BasicNack(args.DeliveryTag, multiple: false, requeue: false);
    }

    public static int ReadRetryCount(IBasicProperties? properties)
    {
        if (properties?.Headers is not { Count: > 0 } headers
            || !headers.TryGetValue(RetryCountHeader, out var raw)
            || raw is null)
        {
            return 0;
        }

        return raw switch
        {
            byte value => value,
            sbyte value => value,
            short value => value,
            int value => value,
            long value => (int)value,
            byte[] bytes when bytes.Length > 0 && int.TryParse(System.Text.Encoding.UTF8.GetString(bytes), out var parsed) => parsed,
            _ => int.TryParse(raw.ToString(), out var parsed) ? parsed : 0
        };
    }

    private static bool IsTransientConnectionFailure(Exception exception)
    {
        return exception is BrokerUnreachableException
            or SocketException
            or TimeoutException
            or ConnectFailureException
            || exception.InnerException is SocketException or TimeoutException;
    }

    private static void CopyProperties(IBasicProperties? source, IBasicProperties target)
    {
        if (source is null)
        {
            return;
        }

        if (source.IsContentTypePresent())
        {
            target.ContentType = source.ContentType;
        }

        if (source.IsContentEncodingPresent())
        {
            target.ContentEncoding = source.ContentEncoding;
        }

        if (source.IsDeliveryModePresent())
        {
            target.DeliveryMode = source.DeliveryMode;
        }

        if (source.IsPriorityPresent())
        {
            target.Priority = source.Priority;
        }

        if (source.IsCorrelationIdPresent())
        {
            target.CorrelationId = source.CorrelationId;
        }

        if (source.IsReplyToPresent())
        {
            target.ReplyTo = source.ReplyTo;
        }

        if (source.IsExpirationPresent())
        {
            target.Expiration = source.Expiration;
        }

        if (source.IsMessageIdPresent())
        {
            target.MessageId = source.MessageId;
        }

        if (source.IsTimestampPresent())
        {
            target.Timestamp = source.Timestamp;
        }

        if (source.IsTypePresent())
        {
            target.Type = source.Type;
        }

        if (source.IsUserIdPresent())
        {
            target.UserId = source.UserId;
        }

        if (source.IsAppIdPresent())
        {
            target.AppId = source.AppId;
        }

        if (source.Headers is { Count: > 0 })
        {
            target.Headers = new Dictionary<string, object>(source.Headers);
        }
    }
}
