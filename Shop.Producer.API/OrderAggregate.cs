using Shop.Contracts;

namespace Shop.Producer.API;

public sealed class OrderAggregate
{
    private bool _created;
    private bool _placed;
    private bool _paid;
    private bool _shipped;
    private bool _completed;
    private bool _cancelled;
    private Guid _id;
    private string _customerId = "";
    private int _itemCount;
    private decimal _total;

    public List<IEvent> Uncommitted { get; } = new();

    public OrderAggregate(IEnumerable<IEvent> history)
    {
        foreach (var e in history)
            Apply(e);
    }

    public void Create(Guid id, string customerId)
    {
        if (_created)
            throw new InvalidOperationException("Замовлення вже створено.");
        if (string.IsNullOrWhiteSpace(customerId))
            throw new InvalidOperationException("CustomerId не може бути порожнім.");

        Raise(new OrderCreated { OrderId = id, CustomerId = customerId.Trim() });
    }

    public void AddItem(string name, decimal price, decimal quantity)
    {
        if (!_created)
            throw new InvalidOperationException("Замовлення не знайдено.");
        if (_placed || _paid || _shipped || _completed || _cancelled)
            throw new InvalidOperationException("До цього замовлення вже не можна додавати товари.");
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Назва товару не може бути порожньою.");
        if (price <= 0 || quantity <= 0)
            throw new InvalidOperationException("Ціна та кількість мають бути більшими за 0.");

        Raise(new ItemAdded
        {
            OrderId = _id,
            ItemId = _itemCount + 1,
            Name = name.Trim(),
            Price = price,
            Quantity = quantity
        });
    }

    /// <summary>Передає замовлення в обробку іншим сервісам (запускає хореографію).</summary>
    public void Place(int productId, int quantity, bool simulatePaymentFailure)
    {
        if (!_created || _itemCount == 0)
            throw new InvalidOperationException("Не можна оформити замовлення без товарів.");
        if (_placed || _paid || _cancelled)
            throw new InvalidOperationException("Замовлення вже оформлене або скасоване.");

        Raise(new OrderPlaced
        {
            OrderId = _id,
            CustomerId = _customerId,
            ProductId = productId,
            Quantity = quantity,
            Amount = _total,
            SimulatePaymentFailure = simulatePaymentFailure
        });
    }

    public void Pay()
    {
        if (!_created || _itemCount == 0)
            throw new InvalidOperationException("Не можна оплатити замовлення без товарів.");
        if (_paid)
            throw new InvalidOperationException("Замовлення вже оплачене.");
        if (_cancelled)
            throw new InvalidOperationException("Замовлення скасоване.");

        Raise(new OrderPaid { OrderId = _id, Amount = _total });
    }

    public void Ship(string address)
    {
        if (!_paid)
            throw new InvalidOperationException("Спочатку оплатіть замовлення.");
        if (_shipped || _completed || _cancelled)
            throw new InvalidOperationException("Неможливо відправити це замовлення.");
        if (string.IsNullOrWhiteSpace(address))
            throw new InvalidOperationException("Адреса доставки не може бути порожньою.");

        Raise(new OrderShipped { OrderId = _id, Address = address.Trim() });
    }

    public void Complete()
    {
        if (!_shipped || _completed || _cancelled)
            throw new InvalidOperationException("Неможливо завершити це замовлення.");

        Raise(new OrderCompleted { OrderId = _id });
    }

    public void Cancel(string reason)
    {
        if (!_created || _shipped || _completed || _cancelled)
            throw new InvalidOperationException("Неможливо скасувати це замовлення.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new InvalidOperationException("Вкажіть причину скасування.");

        Raise(new OrderCancelled { OrderId = _id, Reason = reason.Trim() });
    }

    private void Raise(IEvent e)
    {
        Apply(e);
        Uncommitted.Add(e);
    }

    private void Apply(IEvent e)
    {
        switch (e)
        {
            case OrderCreated c:
                _created = true;
                _id = c.OrderId;
                _customerId = c.CustomerId;
                break;
            case ItemAdded i:
                _itemCount++;
                _total += i.Price * i.Quantity;
                break;
            case OrderPlaced:
                _placed = true;
                break;
            case OrderPaid:
                _paid = true;
                break;
            case OrderShipped:
                _shipped = true;
                break;
            case OrderCompleted:
                _completed = true;
                break;
            case OrderCancelled:
                _cancelled = true;
                break;
        }
    }
}
