using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Shop.Common;

/// <summary>
/// Спільне підключення OpenTelemetry для всіх сервісів.
/// Адреса колектора (Jaeger) береться зі змінної середовища OTEL_EXPORTER_OTLP_ENDPOINT.
/// </summary>
public static class ShopTelemetry
{
    public const string SourceName = "Shop";

    /// <summary>Власні span-и (публікація/обробка повідомлень, бізнес-операції).</summary>
    public static readonly ActivitySource Source = new(SourceName);

    public static IServiceCollection AddShopTracing(this IServiceCollection services, string serviceName)
    {
        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(serviceName))
            .WithTracing(t => t
                .AddAspNetCoreInstrumentation(o =>
                    o.Filter = ctx => !IsNoise(ctx.Request.Path.Value, ctx.Request.Method))
                .AddHttpClientInstrumentation(o =>
                    o.FilterHttpRequestMessage = req =>
                        !IsNoise(req.RequestUri?.AbsolutePath, req.Method.Method))
                .AddSource(SourceName)
                .AddOtlpExporter());

        return services;
    }

    // UI опитує сервіси кожні ~1.5 с — такі GET-запити не потрібно засмічувати трасуванням.
    private static bool IsNoise(string? path, string method)
    {
        if (path is null || !string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
            return false;

        return !path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
               || path.StartsWith("/api/readmodel", StringComparison.OrdinalIgnoreCase)
               || path.StartsWith("/api/notifications", StringComparison.OrdinalIgnoreCase)
               || path.StartsWith("/api/inventory/stock", StringComparison.OrdinalIgnoreCase)
               || path.Equals("/api/catalog/products", StringComparison.OrdinalIgnoreCase);
    }
}
