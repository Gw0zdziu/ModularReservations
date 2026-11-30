namespace ModularReservations.Shared.Infrastructure.Messaging.Inbox;

public class InboxMessage
{
    public Guid Id { get; set; }
    public string EventHandlerName { get; set; }

}
