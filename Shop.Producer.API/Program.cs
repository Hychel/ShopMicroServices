using Shop.Common;
using Shop.Producer.API;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddShopTracing("shop-order");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<InMemoryEventStore>();
builder.Services.AddSingleton<EventPublisher>();
builder.Services.AddSingleton<OrderService>();
builder.Services.AddSingleton<Downstream>();

// Іменовані HTTP-клієнти до сусідніх сервісів (адреси — з конфігурації / змінних середовища).
foreach (var (name, key, fallback) in new[]
{
    ("catalog", "Services:Catalog", "http://localhost:5101"),
    ("inventory", "Services:Inventory", "http://localhost:5102"),
    ("payment", "Services:Payment", "http://localhost:5103")
})
{
    builder.Services.AddHttpClient(name, client =>
    {
        client.BaseAddress = new Uri(builder.Configuration[key] ?? fallback);
        client.Timeout = TimeSpan.FromSeconds(5);
    });
}

builder.Services.AddHostedService<OrderSagaConsumer>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();
