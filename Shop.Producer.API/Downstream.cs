using System.Net.Http.Json;
using Shop.Contracts;

namespace Shop.Producer.API;

/// <summary>Синхронні REST-виклики до інших сервісів (класичний варіант).</summary>
public sealed class Downstream
{
    private readonly IHttpClientFactory _factory;

    public Downstream(IHttpClientFactory factory)
    {
        _factory = factory;
    }

    public async Task<ProductDto?> GetProductAsync(int id)
    {
        try
        {
            return await _factory.CreateClient("catalog")
                .GetFromJsonAsync<ProductDto>($"/api/catalog/products/{id}");
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task<(bool Ok, string? Reason)> ReserveAsync(ReserveRequest request)
    {
        try
        {
            var response = await _factory.CreateClient("inventory")
                .PostAsJsonAsync("/api/inventory/reserve", request);
            var body = await TryRead<ReserveResponse>(response);

            return response.IsSuccessStatusCode
                ? (true, null)
                : (false, body?.Reason ?? $"Inventory.Service повернув HTTP {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            return (false, $"Inventory.Service недоступний: {ex.Message}");
        }
    }

    public async Task<(bool Ok, string? Reason)> ChargeAsync(ChargeRequest request)
    {
        try
        {
            var response = await _factory.CreateClient("payment")
                .PostAsJsonAsync("/api/payments/charge", request);
            var body = await TryRead<ChargeResponse>(response);

            return response.IsSuccessStatusCode
                ? (true, null)
                : (false, body?.Reason ?? $"Payment.Service повернув HTTP {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            return (false, $"Payment.Service недоступний: {ex.Message}");
        }
    }

    private static async Task<T?> TryRead<T>(HttpResponseMessage response) where T : class
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>();
        }
        catch
        {
            return null;
        }
    }
}
