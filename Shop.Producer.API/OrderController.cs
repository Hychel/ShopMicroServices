using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Shop.Contracts;

namespace Shop.Producer.API;

[ApiController]
[Route("api/orders")]
public sealed class OrderController : ControllerBase
{
    private readonly OrderService _orders;
    private readonly Downstream _downstream;

    public OrderController(OrderService orders, Downstream downstream)
    {
        _orders = orders;
        _downstream = downstream;
    }

    // ===================== Команди з лабораторної №2 =====================

    [HttpPost("create")]
    public IActionResult Create([FromBody] CreateOrderRequest request)
    {
        var id = Guid.NewGuid();
        var aggregate = new OrderAggregate(Array.Empty<IEvent>());

        try
        {
            aggregate.Create(id, request.CustomerId);
            _orders.Commit(id, aggregate);
            return Ok(new { OrderId = id });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("{id:guid}/items")]
    public IActionResult AddItem(Guid id, [FromBody] AddItemRequest request) =>
        Execute(id, a => a.AddItem(request.Name, request.Price, request.Quantity));

    [HttpPost("{id:guid}/pay")]
    public IActionResult Pay(Guid id) => Execute(id, a => a.Pay());

    [HttpPost("{id:guid}/ship")]
    public IActionResult Ship(Guid id, [FromBody] ShipRequest request) =>
        Execute(id, a => a.Ship(request.Address));

    [HttpPost("{id:guid}/complete")]
    public IActionResult Complete(Guid id) => Execute(id, a => a.Complete());

    [HttpPost("{id:guid}/cancel")]
    public IActionResult Cancel(Guid id, [FromBody] CancelRequest request) =>
        Execute(id, a => a.Cancel(request.Reason));

    // ===================== Лабораторна №3: два варіанти однієї функції =====================

    /// <summary>
    /// ВАРІАНТ A — КЛАСИЧНИЙ: Order.Service послідовно й синхронно викликає
    /// Catalog → Inventory → Payment по REST і чекає відповідь на кожному кроці.
    /// </summary>
    [HttpPost("checkout-classic")]
    public async Task<IActionResult> CheckoutClassic([FromBody] CheckoutRequest request)
    {
        var sw = Stopwatch.StartNew();

        var product = await _downstream.GetProductAsync(request.ProductId);
        if (product is null)
            return BadRequest(new { error = "Товар не знайдено в каталозі." });

        var id = Guid.NewGuid();
        var aggregate = new OrderAggregate(Array.Empty<IEvent>());

        try
        {
            aggregate.Create(id, request.CustomerId);
            aggregate.AddItem(product.Name, product.Price, request.Quantity);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }

        _orders.Commit(id, aggregate); // OrderCreated + ItemAdded

        // Крок 1: склад (синхронно)
        var reserve = await _downstream.ReserveAsync(new ReserveRequest(id, request.ProductId, request.Quantity));
        string? failure = reserve.Ok ? null : $"Немає товару: {reserve.Reason}";

        // Крок 2: оплата (синхронно)
        if (failure is null)
        {
            var amount = product.Price * request.Quantity;
            var charge = await _downstream.ChargeAsync(new ChargeRequest(id, amount, request.SimulatePaymentFailure));
            if (!charge.Ok)
                failure = $"Оплата не пройшла: {charge.Reason}";
        }

        // Крок 3: фіналізація або компенсація
        if (failure is null)
        {
            aggregate.Pay();
            aggregate.Ship("Нова пошта, відділення №1 (автоматично)");
            aggregate.Complete();
        }
        else
        {
            aggregate.Cancel(failure);
        }

        _orders.Commit(id, aggregate);
        sw.Stop();

        return Ok(new
        {
            OrderId = id,
            Flow = "classic",
            Status = failure is null ? "Completed" : "Cancelled",
            Reason = failure,
            ElapsedMs = sw.ElapsedMilliseconds
        });
    }

    /// <summary>
    /// ВАРІАНТ B — EVENT-DRIVEN (хореографія): Order.Service лише публікує OrderPlaced і одразу
    /// відповідає клієнту. Далі Inventory → Payment → Order реагують на події самостійно.
    /// </summary>
    [HttpPost("checkout")]
    public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request)
    {
        var sw = Stopwatch.StartNew();

        var product = await _downstream.GetProductAsync(request.ProductId);
        if (product is null)
            return BadRequest(new { error = "Товар не знайдено в каталозі." });

        var id = Guid.NewGuid();
        var aggregate = new OrderAggregate(Array.Empty<IEvent>());

        try
        {
            aggregate.Create(id, request.CustomerId);
            aggregate.AddItem(product.Name, product.Price, request.Quantity);
            aggregate.Place(request.ProductId, request.Quantity, request.SimulatePaymentFailure);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }

        _orders.Commit(id, aggregate); // OrderCreated + ItemAdded + OrderPlaced
        sw.Stop();

        return Ok(new
        {
            OrderId = id,
            Flow = "event-driven",
            Status = "Placed (обробка триває асинхронно)",
            Reason = (string?)null,
            ElapsedMs = sw.ElapsedMilliseconds
        });
    }

    private IActionResult Execute(Guid id, Action<OrderAggregate> command)
    {
        try
        {
            var added = _orders.Execute(id, command);
            return Ok(new { OrderId = id, EventsAdded = added });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}

public sealed class CreateOrderRequest
{
    public string CustomerId { get; set; } = "";
}

public sealed class AddItemRequest
{
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Quantity { get; set; }
}

public sealed class ShipRequest
{
    public string Address { get; set; } = "";
}

public sealed class CancelRequest
{
    public string Reason { get; set; } = "";
}

public sealed class CheckoutRequest
{
    public string CustomerId { get; set; } = "";
    public int ProductId { get; set; }
    public int Quantity { get; set; } = 1;
    public bool SimulatePaymentFailure { get; set; }
}
