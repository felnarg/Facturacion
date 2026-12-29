namespace FacturacionElectronica.Application.Abstractions;

public interface IIntegrationEventPublisher
{
    void Publish(string eventName, object eventData);
}
