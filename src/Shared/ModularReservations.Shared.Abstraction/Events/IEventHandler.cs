using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Shared.Events;

public interface IEventHandler<in TEvent> where TEvent : IEvent
{
    Task HandleAsync(TEvent @event, Guid messageId, CancellationToken cancellationToken = default);
}
