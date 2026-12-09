using Shop.Contracts;

namespace Shop.Producer.API;

public sealed class InMemoryEventStore
{
    private readonly Dictionary<Guid, List<IEvent>> _events = new();
    private readonly object _sync = new();

    public IReadOnlyList<IEvent> GetEvents(Guid orderId)
    {
        lock (_sync)
            return _events.TryGetValue(orderId, out var history)
                ? history.ToList()
                : new List<IEvent>();
    }

    public void SaveEvents(Guid orderId, IEnumerable<IEvent> events)
    {
        lock (_sync)
        {
            if (!_events.TryGetValue(orderId, out var history))
            {
                history = new List<IEvent>();
                _events[orderId] = history;
            }

            history.AddRange(events);
        }
    }
}
