using Shop.Common;
using Shop.Consumer.Notifications;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddShopTracing("shop-notifications");
builder.Services.AddSingleton<NotificationStore>();
builder.Services.AddHostedService<NotificationConsumer>();

var app = builder.Build();

app.MapGet("/api/notifications", (NotificationStore store) => store.All());

app.Run();
