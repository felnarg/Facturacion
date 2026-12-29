using FacturacionElectronica.Application.Abstractions;

namespace FacturacionElectronica.Infrastructure.EventBus;

public sealed class IntegrationEventPublisher : IIntegrationEventPublisher
{
    private readonly IEventBus _eventBus;

    public IntegrationEventPublisher(IEventBus eventBus)
    {
        _eventBus = eventBus;
    }

    public void Publish(string eventName, object eventData) => _eventBus.Publish(eventName, eventData);
}
