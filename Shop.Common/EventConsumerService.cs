using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shop.Contracts;

namespace Shop.Common;

/// <summary>
/// Базовий фоновий споживач: оголошує чергу, прив'язує її до обмінника за routing key,
/// десеріалізує подію, продовжує трасування і викликає Handle().
/// Це замінює Console.ReadLine() з лаби 2 — у контейнері немає термінала, тому процес
/// утримується як BackgroundService усередині веб-хоста.
/// </summary>
public abstract class EventConsumerService : BackgroundService
{
    private readonly string _host;

    protected EventConsumerService(IConfiguration configuration)
    {
        _host = configuration["RabbitMQ:Host"] ?? "localhost";
    }

    protected abstract string QueueName { get; }
    protected abstract string[] RoutingKeys { get; }
    protected abstract void Handle(IEvent evt);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield(); // не блокуємо старт хоста, поки чекаємо на RabbitMQ

        using var connection = RabbitConnection.ConnectWithRetry(_host, stoppingToken);
        using var channel = connection.CreateModel();

        channel.ExchangeDeclare(Routing.Exchange, ExchangeType.Topic, durable: true);
        channel.QueueDeclare(QueueName, durable: true, exclusive: false, autoDelete: false);
        foreach (var key in RoutingKeys)
            channel.QueueBind(QueueName, Routing.Exchange, key);
        channel.BasicQos(0, 1, false);

        var consumer = new EventingBasicConsumer(channel);
        consumer.Received += (_, ea) => OnReceived(channel, ea);
        channel.BasicConsume(QueueName, autoAck: false, consumer);

        Console.WriteLine($"[{QueueName}] Підписано на: {string.Join(", ", RoutingKeys)}");

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // нормальне завершення
        }
    }

    private void OnReceived(IModel channel, BasicDeliverEventArgs ea)
    {
        var parent = default(ActivityContext);
        string? typeName = null;

        if (ea.BasicProperties.Headers is { } headers)
        {
            if (headers.TryGetValue("traceparent", out var tp))
                ActivityContext.TryParse(AsString(tp), null, out parent);
            if (headers.TryGetValue("EventType", out var et))
                typeName = AsString(et);
        }

        using var activity = ShopTelemetry.Source.StartActivity(
            $"process {ea.RoutingKey}", ActivityKind.Consumer, parent);
        activity?.SetTag("messaging.system", "rabbitmq");
        activity?.SetTag("messaging.destination.name", QueueName);
        activity?.SetTag("messaging.rabbitmq.destination.routing_key", ea.RoutingKey);

        try
        {
            if (typeName is null)
                throw new InvalidOperationException("У повідомленні відсутній заголовок EventType.");

            var evt = (IEvent?)JsonSerializer.Deserialize(
                          Encoding.UTF8.GetString(ea.Body.Span), Routing.TypeFor(typeName))
                      ?? throw new InvalidOperationException("Не вдалося прочитати подію.");

            activity?.SetTag("order.id", evt.OrderId.ToString());
            Handle(evt);
            channel.BasicAck(ea.DeliveryTag, false);
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            Console.WriteLine($"[{QueueName} error] {ex.Message}");
            channel.BasicNack(ea.DeliveryTag, false, requeue: false);
        }
    }

    private static string? AsString(object? value) => value switch
    {
        byte[] bytes => Encoding.UTF8.GetString(bytes),
        string s => s,
        _ => null
    };
}
