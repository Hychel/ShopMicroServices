using Shop.Common;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddShopTracing("shop-gateway");
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

// UI (wwwroot/index.html) віддається самим gateway, тому CORS не потрібен.
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapReverseProxy();

app.Run();
