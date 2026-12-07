namespace ModularReservations.Shared.Interfaces.Event;

public interface IEventHandler<in TEvent> where TEvent : IEvent
{
    Task HandleAsync(TEvent @event, Guid messageId, CancellationToken cancellationToken = default);
}
