using Shop.Common;
using Shop.Contracts;

namespace Shop.Inventory.Service;

/// <summary>Хореографія, крок 2: слухає order.placed і публікує stock.reserved / stock.rejected.</summary>
public sealed class InventoryConsumer : EventConsumerService
{
    private readonly StockStore _stock;
    private readonly EventPublisher _publisher;

    public InventoryConsumer(IConfiguration configuration, StockStore stock, EventPublisher publisher)
        : base(configuration)
    {
        _stock = stock;
        _publisher = publisher;
    }

    protected override string QueueName => "inventory.orders";
    protected override string[] RoutingKeys => new[] { "order.placed" };

    protected override void Handle(IEvent evt)
    {
        if (evt is not OrderPlaced placed)
            return;

        var (ok, reason) = _stock.Reserve(placed.OrderId, placed.ProductId, placed.Quantity);

        if (ok)
        {
            Console.WriteLine($"[Inventory] Зарезервовано товар {placed.ProductId} x{placed.Quantity} для {placed.OrderId}");
            _publisher.Publish(new StockReserved
            {
                OrderId = placed.OrderId,
                ProductId = placed.ProductId,
                Quantity = placed.Quantity,
                Amount = placed.Amount,
                SimulatePaymentFailure = placed.SimulatePaymentFailure
            });
        }
        else
        {
            Console.WriteLine($"[Inventory] Відмова для {placed.OrderId}: {reason}");
            _publisher.Publish(new StockRejected { OrderId = placed.OrderId, Reason = reason ?? "Невідома причина" });
        }
    }
}
