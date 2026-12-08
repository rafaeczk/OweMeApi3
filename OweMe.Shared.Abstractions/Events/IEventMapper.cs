using OweMe.Shared.Abstractions.Kernel;

namespace OweMe.Shared.Abstractions.Events;

public interface IEventMapper
{
    IIntegrationEvent? Map(IDomainEvent @event);
    IEnumerable<IIntegrationEvent> Map(IEnumerable<IDomainEvent> events);
}
