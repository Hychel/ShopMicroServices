using Shop.Common;
using Shop.Contracts;

namespace Shop.Payment.Service;

/// <summary>Хореографія, крок 3: слухає stock.reserved і публікує payment.processed / payment.failed.</summary>
public sealed class PaymentConsumer : EventConsumerService
{
    private readonly PaymentLedger _ledger;
    private readonly EventPublisher _publisher;

    public PaymentConsumer(IConfiguration configuration, PaymentLedger ledger, EventPublisher publisher)
        : base(configuration)
    {
        _ledger = ledger;
        _publisher = publisher;
    }

    protected override string QueueName => "payments.orders";
    protected override string[] RoutingKeys => new[] { "stock.reserved" };

    protected override void Handle(IEvent evt)
    {
        if (evt is not StockReserved reserved)
            return;

        var result = _ledger.Charge(reserved.OrderId, reserved.Amount, reserved.SimulatePaymentFailure);

        if (result.Success)
        {
            Console.WriteLine($"[Payment] Оплачено {reserved.Amount:0.00} грн за замовлення {reserved.OrderId}");
            _publisher.Publish(new PaymentProcessed { OrderId = reserved.OrderId, Amount = reserved.Amount });
        }
        else
        {
            Console.WriteLine($"[Payment] ПОМИЛКА оплати {reserved.OrderId}: {result.Reason}");
            _publisher.Publish(new PaymentFailed { OrderId = reserved.OrderId, Reason = result.Reason ?? "Невідома причина" });
        }
    }
}
