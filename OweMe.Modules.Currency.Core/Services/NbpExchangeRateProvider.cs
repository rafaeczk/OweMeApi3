using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using OweMe.Modules.Currency.Contracts.Exceptions;

namespace OweMe.Modules.Currency.Core.Services;

internal sealed class NbpExchangeRateProvider(
    HttpClient httpClient,
    CurrencyOptions options,
    IMemoryCache cache) : IExchangeRateProvider
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new(StringComparer.OrdinalIgnoreCase);

    private readonly HttpClient httpClient = httpClient;
    private readonly CurrencyOptions options = options;
    private readonly IMemoryCache cache = cache;

    public async Task<decimal> GetRateToPlnAsync(string currency, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(currency))
            throw new ExchangeRateUnavailableException(currency, "Currency code is required.");

        var normalized = currency.Trim().ToUpperInvariant();
        if (normalized == "PLN")
            return 1m;

        var table = string.IsNullOrWhiteSpace(options.Table) ? "A" : options.Table.Trim().ToUpperInvariant();
        var cacheKey = $"nbp:rate:{table}:{normalized}";

        if (cache.TryGetValue(cacheKey, out decimal cachedRate))
            return cachedRate;

        var gate = Locks.GetOrAdd(cacheKey, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            if (cache.TryGetValue(cacheKey, out cachedRate))
                return cachedRate;

            var rate = await FetchRateFromNbpAsync(table, normalized, ct);
            var cacheMinutes = options.CacheDurationMinutes > 0 ? options.CacheDurationMinutes : 30;
            cache.Set(cacheKey, rate, TimeSpan.FromMinutes(cacheMinutes));
            return rate;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<decimal> FetchRateFromNbpAsync(string table, string normalized, CancellationToken ct)
    {
        var requestUri = $"exchangerates/rates/{table}/{Uri.EscapeDataString(normalized)}/?format=json";

        NbpRateResponse? response;
        try
        {
            using var httpResponse = await httpClient.GetAsync(requestUri, ct);
            if (!httpResponse.IsSuccessStatusCode)
                throw new ExchangeRateUnavailableException(normalized, $"NBP API returned {(int)httpResponse.StatusCode}.");

            response = await httpResponse.Content.ReadFromJsonAsync<NbpRateResponse>(cancellationToken: ct);
        }
        catch (ExchangeRateUnavailableException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            throw new ExchangeRateUnavailableException(normalized, ex.Message);
        }

        var rate = response?.Rates?.FirstOrDefault()?.Mid;
        if (rate is null || rate <= 0m)
            throw new ExchangeRateUnavailableException(normalized, "Rate was missing or non-positive.");

        return rate.Value;
    }

    private sealed class NbpRateResponse
    {
        [JsonPropertyName("rates")]
        public List<NbpRateItem>? Rates { get; set; }
    }

    private sealed class NbpRateItem
    {
        [JsonPropertyName("mid")]
        public decimal Mid { get; set; }
    }
}
