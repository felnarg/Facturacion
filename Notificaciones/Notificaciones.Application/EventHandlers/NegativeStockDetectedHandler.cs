using Facturacion.Shared.Events;
using Notificaciones.Application.Abstractions;

namespace Notificaciones.Application.EventHandlers;

public sealed class NegativeStockDetectedHandler
{
    private readonly IInternalNotificationService _service;

    public NegativeStockDetectedHandler(IInternalNotificationService service)
    {
        _service = service;
    }

    public Task HandleAsync(NegativeStockDetected evento, CancellationToken cancellationToken = default)
    {
        return _service.CreateNegativeStockWarningAsync(evento, cancellationToken);
    }
}
