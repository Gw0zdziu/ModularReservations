using ModularReservations.Shared.Exceptions;

namespace ModularReservations.Shared.Infrastructure.Exceptions;

public sealed class EventTypeNotFoundException : AppException
{
    public string Key { get; private set; }
    public EventTypeNotFoundException(string key) : base($"No event types registered with key '{key}'.")
    {
        Key = key;
    }
}
