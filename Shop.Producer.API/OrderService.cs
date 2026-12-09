using Shop.Common;
using Shop.Contracts;

namespace Shop.Producer.API;

/// <summary>
/// Command side: завантажує агрегат з Event Store, виконує команду,
/// зберігає нові події та публікує їх у RabbitMQ.
/// </summary>
public sealed class OrderService
{
    private readonly InMemoryEventStore _store;
    private readonly EventPublisher _publisher;

    public OrderService(InMemoryEventStore store, EventPublisher publisher)
    {
        _store = store;
        _publisher = publisher;
    }

    public int Execute(Guid id, Action<OrderAggregate> command)
    {
        var aggregate = new OrderAggregate(_store.GetEvents(id));
        command(aggregate);
        return Commit(id, aggregate);
    }

    public int Commit(Guid id, OrderAggregate aggregate)
    {
        var count = aggregate.Uncommitted.Count;
        _store.SaveEvents(id, aggregate.Uncommitted);
        foreach (var evt in aggregate.Uncommitted)
            _publisher.Publish(evt);
        aggregate.Uncommitted.Clear();
        return count;
    }
}
