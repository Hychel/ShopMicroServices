using Shop.Common;
using Shop.Consumer.Projection;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddShopTracing("shop-projection");
builder.Services.AddSingleton<ReadModelStore>();
builder.Services.AddHostedService<ProjectionConsumer>();

var app = builder.Build();

// Query side: клієнт читає готову проєкцію, а не відтворює події.
app.MapGet("/api/readmodel/orders", (ReadModelStore store) => store.GetAll());

app.Run();
