using Shop.Common;
using Shop.Contracts;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddShopTracing("shop-catalog");

var app = builder.Build();

// Власна "база" сервісу (Database-per-Service) — для лаби достатньо пам'яті.
var products = new[]
{
    new ProductDto(1, "iPhone 15", 50000m),
    new ProductDto(2, "Клавіатура", 1200m),
    new ProductDto(3, "Навушники", 2500m),
    new ProductDto(4, "Ноутбук", 35000m)
};

app.MapGet("/api/catalog/products", () => products);

app.MapGet("/api/catalog/products/{id:int}", (int id) =>
    products.FirstOrDefault(p => p.Id == id) is { } product
        ? Results.Ok(product)
        : Results.NotFound());

app.Run();
