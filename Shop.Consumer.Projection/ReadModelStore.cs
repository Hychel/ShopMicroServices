namespace Shop.Consumer.Projection;

/// <summary>Read Model (Query side). Потокобезпечна, бо пишемо з consumer-потоку, а читаємо з HTTP.</summary>
public sealed class ReadModelStore
{
    private readonly Dictionary<Guid, OrderView> _orders = new();
    private readonly object _sync = new();

    public void Upsert(OrderView order)
    {
        lock (_sync)
            _orders[order.Id] = order;
    }

    public bool Update(Guid id, Action<OrderView> change)
    {
        lock (_sync)
        {
            if (!_orders.TryGetValue(id, out var view))
                return false;
            change(view);
            return true;
        }
    }

    public OrderView? Get(Guid id)
    {
        lock (_sync)
            return _orders.TryGetValue(id, out var view) ? view.Clone() : null;
    }

    public IReadOnlyList<OrderView> GetAll()
    {
        lock (_sync)
            return _orders.Values.Select(v => v.Clone()).Reverse().ToList();
    }
}
