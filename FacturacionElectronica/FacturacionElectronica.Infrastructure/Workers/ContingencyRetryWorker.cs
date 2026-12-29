using FacturacionElectronica.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FacturacionElectronica.Infrastructure.Workers;

public sealed class ContingencyRetryWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ContingencyRetryWorker> _logger;

    public ContingencyRetryWorker(IServiceScopeFactory scopeFactory, ILogger<ContingencyRetryWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ContingencyRetryWorker iniciado. Ventana DIAN: 48 horas.");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var emission = scope.ServiceProvider.GetRequiredService<IDocumentEmissionService>();
                var processed = await emission.ProcessContingencyQueueAsync(stoppingToken);
                if (processed > 0)
                {
                    _logger.LogInformation("Cola de contingencia procesó {Count} documentos.", processed);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error procesando la cola de contingencia DIAN.");
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }
}
