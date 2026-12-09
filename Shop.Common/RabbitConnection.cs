using RabbitMQ.Client;

namespace Shop.Common;

public static class RabbitConnection
{
    /// <summary>
    /// RabbitMQ у Docker стартує повільніше за наші сервіси, тому пробуємо підключитись кілька разів.
    /// </summary>
    public static IConnection ConnectWithRetry(string host, CancellationToken ct = default)
    {
        var factory = new ConnectionFactory { HostName = host };

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return factory.CreateConnection();
            }
            catch (Exception ex) when (attempt < 40 && !ct.IsCancellationRequested)
            {
                Console.WriteLine($"[RabbitMQ] Спроба {attempt}: {ex.GetType().Name}. Повтор через 3 с...");
                Thread.Sleep(3000);
            }
        }
    }
}
