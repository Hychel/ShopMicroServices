using Shop.Common;
using Shop.Contracts;

namespace Shop.Consumer.Notifications;

/// <summary>Фільтрація за routing key: лише order.completed та order.cancelled.</summary>
public sealed class NotificationConsumer : EventConsumerService
{
    private readonly NotificationStore _store;

    public NotificationConsumer(IConfiguration configuration, NotificationStore store) : base(configuration)
    {
        _store = store;
    }

    protected override string QueueName => "orders.notifications";
    protected override string[] RoutingKeys => new[] { "order.cancelled", "order.completed" };

    protected override void Handle(IEvent evt)
    {
        string message;
        switch (evt)
        {
            case OrderCancelled e:
                message = $"Замовлення {e.OrderId} скасовано. Причина: {e.Reason}";
                break;
            case OrderCompleted e:
                message = $"Замовлення {e.OrderId} успішно завершене.";
                break;
            default:
                return;
        }

        Console.WriteLine($"[Notifications] 📧 Надіслано лист клієнту: {message}");
        _store.Add(evt.OrderId, message);
    }
}
