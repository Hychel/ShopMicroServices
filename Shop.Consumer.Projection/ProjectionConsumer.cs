using Shop.Common;
using Shop.Contracts;

namespace Shop.Consumer.Projection;

public sealed class ProjectionConsumer : EventConsumerService
{
    private readonly ReadModelStore _store;

    public ProjectionConsumer(IConfiguration configuration, ReadModelStore store) : base(configuration)
    {
        _store = store;
    }

    protected override string QueueName => "orders.projection";
    protected override string[] RoutingKeys => new[] { "order.#" };

    protected override void Handle(IEvent evt)
    {
        var known = true;

        switch (evt)
        {
            case OrderCreated e:
                _store.Upsert(new OrderView { Id = e.OrderId, Customer = e.CustomerId });
                break;
            case ItemAdded e:
                known = _store.Update(e.OrderId, v =>
                {
                    v.Total += e.Price * e.Quantity;
                    v.Items.Add($"{e.Name} x {e.Quantity}");
                });
                break;
            case OrderPlaced e:
                known = _store.Update(e.OrderId, v => v.Status = "Placed");
                break;
            case OrderPaid e:
                known = _store.Update(e.OrderId, v => v.Status = "Paid");
                break;
            case OrderShipped e:
                known = _store.Update(e.OrderId, v => v.Status = "Shipped");
                break;
            case OrderCompleted e:
                known = _store.Update(e.OrderId, v => v.Status = "Completed");
                break;
            case OrderCancelled e:
                known = _store.Update(e.OrderId, v =>
                {
                    v.Status = "Cancelled";
                    v.Note = e.Reason;
                });
                break;
            default:
                Console.WriteLine($"[Projection] Непідтримувана подія {evt.GetType().Name}");
                return;
        }

        if (!known)
        {
            Console.WriteLine($"[Projection warning] Не знайдено проєкцію для замовлення {evt.OrderId}.");
            return;
        }

        var order = _store.Get(evt.OrderId);
        if (order is not null)
            Console.WriteLine($"[Read Model] {order}");
    }
}
