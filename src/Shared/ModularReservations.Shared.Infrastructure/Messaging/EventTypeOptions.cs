using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using ModularReservations.Shared.Infrastructure.Exceptions;
using ModularReservations.Shared.Interfaces.Event;

namespace ModularReservations.Shared.Infrastructure.Messaging;

public class EventTypeOptions
{
    private Dictionary<string, List<Type>> Types { get; } = new();
    private Dictionary<Type, string> Keys { get; } = new();

    public EventTypeOptions Register<TEvent>(string valueKey) where TEvent : IEvent
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(valueKey);
        if (Keys.ContainsKey(typeof(TEvent)))
        {
            throw new ArgumentException($"Event type {typeof(TEvent).Name} is already registered.");
        }
        if (!Types.TryGetValue(valueKey, out var types))
        {
            var newListTypes = new List<Type> { typeof(TEvent) };
            Types.Add(valueKey, newListTypes);
        }
        else
        {
            types.Add(typeof(TEvent));
        }

        Keys.Add(typeof(TEvent), valueKey);
        return this;
    }

    public IReadOnlyList<Type> GetTypes(string key)
    {
        Types.TryGetValue(key, out var listTypes);
        if (listTypes != null)
        {
            return new ReadOnlyCollection<Type>(listTypes);
        }
        else
        {
            throw new EventTypeNotFoundException(key);
        }
    }

    public bool TryGetKey(Type type, [MaybeNullWhen(false)]out string key)
    {
        return Keys.TryGetValue(type, out key);
    }
}
