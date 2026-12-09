using Shop.Common;
using Shop.Contracts;

namespace Shop.Producer.API;

/// <summary>
/// Хореографія, крок 4 (фінал): Order.Service реагує на події інших сервісів.
///   payment.processed → оплата, відправка, завершення;
///   payment.failed / stock.rejected → скасування (компенсація).
/// </summary>
public sealed class OrderSagaConsumer : EventConsumerService
{
    private readonly OrderService _orders;

    public OrderSagaConsumer(IConfiguration configuration, OrderService orders) : base(configuration)
    {
        _orders = orders;
    }

    protected override string QueueName => "orders.saga";
    protected override string[] RoutingKeys => new[] { "payment.processed", "payment.failed", "stock.rejected" };

    protected override void Handle(IEvent evt)
    {
        switch (evt)
        {
            case PaymentProcessed e:
                _orders.Execute(e.OrderId, a =>
                {
                    a.Pay();
                    a.Ship("Нова пошта, відділення №1 (автоматично)");
                    a.Complete();
                });
                break;

            case PaymentFailed e:
                _orders.Execute(e.OrderId, a => a.Cancel($"Оплата не пройшла: {e.Reason}"));
                break;

            case StockRejected e:
                _orders.Execute(e.OrderId, a => a.Cancel($"Немає товару: {e.Reason}"));
                break;
        }
    }
}
