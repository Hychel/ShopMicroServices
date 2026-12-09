using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;
using Shop.Contracts;

namespace Shop.Common;

/// <summary>
/// Публікація подій у Topic Exchange "shop.events".
/// Додає W3C-заголовок traceparent, щоб трасування продовжувалось у споживачів.
/// </summary>
public sealed class EventPublisher : IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly object _sync = new();

    public EventPublisher(IConfiguration configuration)
    {
        var host = configuration["RabbitMQ:Host"] ?? "localhost";
        _connection = RabbitConnection.ConnectWithRetry(host);
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(Routing.Exchange, ExchangeType.Topic, durable: true);
    }

    public void Publish(IEvent e)
    {
        var key = Routing.KeyFor(e);

        using var activity = ShopTelemetry.Source.StartActivity($"publish {key}", ActivityKind.Producer);
        activity?.SetTag("messaging.system", "rabbitmq");
        activity?.SetTag("messaging.destination.name", Routing.Exchange);
        activity?.SetTag("messaging.rabbitmq.destination.routing_key", key);
        activity?.SetTag("order.id", e.OrderId.ToString());

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(e, e.GetType()));

        lock (_sync) // IModel не є потокобезпечним
        {
            var props = _channel.CreateBasicProperties();
            props.Persistent = true;
            props.Headers = new Dictionary<string, object>
            {
                ["EventType"] = Encoding.UTF8.GetBytes(e.GetType().Name)
            };
            if (activity?.Id is { } traceParent)
                props.Headers["traceparent"] = Encoding.UTF8.GetBytes(traceParent);

            _channel.BasicPublish(Routing.Exchange, key, props, body);
        }
    }

    public void Dispose()
    {
        _channel.Dispose();
        _connection.Dispose();
    }
}
