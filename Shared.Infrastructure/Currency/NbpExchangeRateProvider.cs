using System.Net.Http.Json;
using System.Text.Json.Serialization;
using OweMe.Shared.Abstractions.Currency;

namespace OweMe.Shared.Infrastructure.Currency;

internal sealed class NbpExchangeRateProvider(HttpClient httpClient, CurrencyOptions options) : IExchangeRateProvider
{
    private readonly HttpClient httpClient = httpClient;
    private readonly CurrencyOptions options = options;

    public async Task<decimal> GetRateToPlnAsync(string currency, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(currency))
            throw new ExchangeRateUnavailableException(currency, "Currency code is required.");

        var normalized = currency.Trim().ToUpperInvariant();
        if (normalized == "PLN")
            return 1m;

        var table = string.IsNullOrWhiteSpace(options.Table) ? "A" : options.Table.Trim().ToUpperInvariant();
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
