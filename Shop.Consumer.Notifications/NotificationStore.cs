namespace Shop.Consumer.Notifications;

public sealed record NotificationRecord(DateTime At, Guid OrderId, string Message);

public sealed class NotificationStore
{
    private readonly List<NotificationRecord> _items = new();
    private readonly object _sync = new();

    public void Add(Guid orderId, string message)
    {
        lock (_sync)
            _items.Add(new NotificationRecord(DateTime.UtcNow, orderId, message));
    }

    public IReadOnlyList<NotificationRecord> All()
    {
        lock (_sync)
            return _items.AsEnumerable().Reverse().ToList();
    }
}
