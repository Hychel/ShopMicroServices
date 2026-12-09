using Shop.Common;
using Shop.Contracts;
using Shop.Inventory.Service;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddShopTracing("shop-inventory");
builder.Services.AddSingleton<StockStore>();
builder.Services.AddSingleton<EventPublisher>();
builder.Services.AddHostedService<InventoryConsumer>();

var app = builder.Build();

app.MapGet("/api/inventory/stock", (StockStore stock) => stock.Snapshot());

// Синхронний (класичний) варіант: Order.Service викликає цей endpoint напряму.
app.MapPost("/api/inventory/reserve", (ReserveRequest request, StockStore stock) =>
{
    var (ok, reason) = stock.Reserve(request.OrderId, request.ProductId, request.Quantity);
    return ok
        ? Results.Ok(new ReserveResponse(true, null))
        : Results.Conflict(new ReserveResponse(false, reason));
});

app.Run();
