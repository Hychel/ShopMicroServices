using Shop.Common;
using Shop.Contracts;
using Shop.Payment.Service;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddShopTracing("shop-payment");
builder.Services.AddSingleton<PaymentLedger>();
builder.Services.AddSingleton<EventPublisher>();
builder.Services.AddHostedService<PaymentConsumer>();

var app = builder.Build();

app.MapGet("/api/payments", (PaymentLedger ledger) => ledger.All());

// Синхронний (класичний) варіант. При збої повертаємо 503 — це видно як помилка в Jaeger.
app.MapPost("/api/payments/charge", (ChargeRequest request, PaymentLedger ledger) =>
{
    var result = ledger.Charge(request.OrderId, request.Amount, request.SimulateFailure);
    return result.Success
        ? Results.Ok(result)
        : Results.Json(result, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();
