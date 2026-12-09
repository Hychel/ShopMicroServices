using System.Diagnostics;
using Shop.Common;
using Shop.Contracts;

namespace Shop.Payment.Service;

public sealed record PaymentRecord(DateTime At, Guid OrderId, decimal Amount, bool Success, string? Reason);

public sealed class PaymentLedger
{
    private readonly List<PaymentRecord> _records = new();
    private readonly object _sync = new();

    public ChargeResponse Charge(Guid orderId, decimal amount, bool simulateFailure)
    {
        using var activity = ShopTelemetry.Source.StartActivity("payment.charge");
        activity?.SetTag("order.id", orderId.ToString());
        activity?.SetTag("payment.amount", (double)amount);

        Thread.Sleep(200); // імітація звернення до зовнішнього платіжного шлюзу

        if (simulateFailure)
        {
            const string reason = "Платіжний шлюз відхилив транзакцію (імітація збою)";
            activity?.SetStatus(ActivityStatusCode.Error, reason);
            activity?.SetTag("error", true);
            Add(new PaymentRecord(DateTime.UtcNow, orderId, amount, false, reason));
            return new ChargeResponse(false, reason);
        }

        Add(new PaymentRecord(DateTime.UtcNow, orderId, amount, true, null));
        return new ChargeResponse(true, null);
    }

    public IReadOnlyList<PaymentRecord> All()
    {
        lock (_sync)
            return _records.AsEnumerable().Reverse().ToList();
    }

    private void Add(PaymentRecord record)
    {
        lock (_sync)
            _records.Add(record);
    }
}
