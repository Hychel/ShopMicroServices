namespace Shop.Contracts;

public interface IEvent
{
    Guid OrderId { get; }
}

// ---------- Події з лабораторної №2 (життєвий цикл замовлення) ----------

public sealed class OrderCreated : IEvent
{
    public Guid OrderId { get; set; }
    public string CustomerId { get; set; } = "";
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public sealed class ItemAdded : IEvent
{
    public Guid OrderId { get; set; }
    public int ItemId { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Quantity { get; set; }
}

public sealed class OrderPaid : IEvent
{
    public Guid OrderId { get; set; }
    public decimal Amount { get; set; }
}

public sealed class OrderShipped : IEvent
{
    public Guid OrderId { get; set; }
    public string Address { get; set; } = "";
}

public sealed class OrderCompleted : IEvent
{
    public Guid OrderId { get; set; }
}

public sealed class OrderCancelled : IEvent
{
    public Guid OrderId { get; set; }
    public string Reason { get; set; } = "";
}

// ---------- Нові події лабораторної №3 (хореографія між сервісами) ----------

/// <summary>Замовлення оформлене клієнтом і передане в обробку (запускає хореографію).</summary>
public sealed class OrderPlaced : IEvent
{
    public Guid OrderId { get; set; }
    public string CustomerId { get; set; } = "";
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
    public bool SimulatePaymentFailure { get; set; }
}

/// <summary>Inventory.Service зарезервував товар.</summary>
public sealed class StockReserved : IEvent
{
    public Guid OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
    public bool SimulatePaymentFailure { get; set; }
}

/// <summary>Inventory.Service не зміг зарезервувати товар.</summary>
public sealed class StockRejected : IEvent
{
    public Guid OrderId { get; set; }
    public string Reason { get; set; } = "";
}

/// <summary>Payment.Service успішно списав кошти.</summary>
public sealed class PaymentProcessed : IEvent
{
    public Guid OrderId { get; set; }
    public decimal Amount { get; set; }
}

/// <summary>Payment.Service не зміг провести оплату.</summary>
public sealed class PaymentFailed : IEvent
{
    public Guid OrderId { get; set; }
    public string Reason { get; set; } = "";
}

public static class Routing
{
    public const string Exchange = "shop.events";

    public static string KeyFor(IEvent e) => e switch
    {
        OrderCreated => "order.created",
        ItemAdded => "order.item_added",
        OrderPaid => "order.paid",
        OrderShipped => "order.shipped",
        OrderCompleted => "order.completed",
        OrderCancelled => "order.cancelled",
        OrderPlaced => "order.placed",
        StockReserved => "stock.reserved",
        StockRejected => "stock.rejected",
        PaymentProcessed => "payment.processed",
        PaymentFailed => "payment.failed",
        _ => throw new ArgumentException($"Невідомий тип події: {e.GetType().Name}")
    };

    public static Type TypeFor(string name)
    {
        var type = typeof(IEvent).Assembly.GetType($"Shop.Contracts.{name}");
        if (type is null || !typeof(IEvent).IsAssignableFrom(type))
            throw new ArgumentException($"Невідомий тип події: {name}");
        return type;
    }
}
