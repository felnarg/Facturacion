using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Notificaciones.Application.EventHandlers;
using Notificaciones.Infrastructure.EventBus;

namespace Notificaciones.API.Workers;

/// <summary>
/// BackgroundService que mantiene la conexión a RabbitMQ activa
/// y despacha los mensajes a los handlers de correo DIAN y stock negativo.
/// </summary>
public sealed class EventConsumerWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EventConsumerWorker> _logger;

    public EventConsumerWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<EventConsumerWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("[Worker] EventConsumerWorker iniciando...");

        var userName = _configuration["RabbitMQ:UserName"];
        var password = _configuration["RabbitMQ:Password"];
        if (userName is not { Length: > 0 } || password is not { Length: > 0 })
        {
            throw new InvalidOperationException("RabbitMQ:UserName y RabbitMQ:Password son obligatorios.");
        }

        using var loggerScope = _scopeFactory.CreateScope();
        var consumerLogger = loggerScope.ServiceProvider.GetRequiredService<ILogger<RabbitMQConsumer>>();
        using var consumer = await RabbitMQConsumer.ConnectAsync(
            hostName: _configuration["RabbitMQ:HostName"] ?? "rabbitmq",
            userName: userName,
            password: password,
            exchangeName: _configuration["RabbitMQ:Exchange"] ?? "facturacion.events",
            queueName: _configuration["RabbitMQ:Queue"] ?? "notificaciones.events",
            logger: consumerLogger,
            cancellationToken: stoppingToken);

        consumer.StartConsuming(
            async evento =>
            {
                using var scope = _scopeFactory.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<FacturaTransmitidaDianHandler>();
                await handler.HandleAsync(evento);
            },
            async evento =>
            {
                using var scope = _scopeFactory.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<NegativeStockDetectedHandler>();
                await handler.HandleAsync(evento, stoppingToken);
            });

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }

        _logger.LogInformation("[Worker] EventConsumerWorker detenido.");
    }
}
