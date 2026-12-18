using Microsoft.EntityFrameworkCore;
using ModularReservations.Shared.Events;
using ModularReservations.Shared.Infrastructure.Messaging.Inbox;
using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Shared.Infrastructure.Events;

public sealed class EventHandlerDecorator<TEvent> : IEventHandler<TEvent> where TEvent : IEvent
{
    private readonly DbContext _dbContext;
    private readonly IEventHandler<TEvent> _eventHandler;

    public EventHandlerDecorator(DbContext dbContext, IEventHandler<TEvent> eventHandler)
    {
        _dbContext = dbContext;
        _eventHandler = eventHandler;
    }

    public async Task HandleAsync(TEvent @event, Guid messageId, CancellationToken cancellationToken = default)
    {
        var eventHandlerName = _eventHandler.GetType().FullName;
        var inbox = await _dbContext.Set<InboxMessage>()
            .AnyAsync(x => x.Id == messageId && x.EventHandlerName == eventHandlerName, cancellationToken);
        if (inbox)
        {
            return;
        }
        var newInboxMessage = new InboxMessage
        {
            Id = messageId,
            EventHandlerName = eventHandlerName!
        };
        _dbContext.Set<InboxMessage>().Add(newInboxMessage);
        try
        {
            await _eventHandler.HandleAsync(@event, messageId, cancellationToken);
        }
        catch
        {
            _dbContext.Entry(newInboxMessage).State = EntityState.Detached;
            throw;
        }
    }


}
