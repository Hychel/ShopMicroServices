using System.Diagnostics;
using Shop.Common;

namespace Shop.Inventory.Service;

public sealed class StockStore
{
    private readonly Dictionary<int, int> _available = new()
    {
        [1] = 10, // iPhone 15
        [2] = 25, // Клавіатура
        [3] = 15, // Навушники
        [4] = 2   // Ноутбук — навмисно мало, щоб показати відмову складу
    };
    private readonly object _sync = new();

    public (bool Ok, string? Reason) Reserve(Guid orderId, int productId, int quantity)
    {
        using var activity = ShopTelemetry.Source.StartActivity("inventory.reserve");
        activity?.SetTag("order.id", orderId.ToString());
        activity?.SetTag("product.id", productId);
        activity?.SetTag("quantity", quantity);

        Thread.Sleep(100); // імітація роботи зі складською БД

        lock (_sync)
        {
            if (quantity <= 0)
                return Fail(activity, "Кількість має бути більшою за 0.");
            if (!_available.TryGetValue(productId, out var left))
                return Fail(activity, $"Товар {productId} не знайдено на складі.");
            if (left < quantity)
                return Fail(activity, $"Недостатньо товару на складі (доступно {left}, потрібно {quantity}).");

            _available[productId] = left - quantity;
            return (true, null);
        }
    }

    public IReadOnlyList<object> Snapshot()
    {
        lock (_sync)
            return _available.Select(kv => (object)new { productId = kv.Key, available = kv.Value }).ToList();
    }

    private static (bool, string?) Fail(Activity? activity, string reason)
    {
        activity?.SetStatus(ActivityStatusCode.Error, reason);
        return (false, reason);
    }
}
