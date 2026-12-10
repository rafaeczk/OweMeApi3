using OweMe.Modules.Currency.Contracts;
using OweMe.Modules.Currency.Contracts.Exceptions;

namespace OweMe.Modules.Currency.Core.Services;

internal sealed class CurrencyModuleApi(
    ICurrencyCatalog catalog,
    IExchangeRateProvider exchangeRateProvider) : ICurrencyModuleApi
{
    private readonly ICurrencyCatalog catalog = catalog;
    private readonly IExchangeRateProvider exchangeRateProvider = exchangeRateProvider;

    public IReadOnlyList<CurrencyDto> GetSupportedCurrencies() => catalog.GetAll();

    public CurrencyDto? GetCurrency(string code) => catalog.Get(code);

    public bool IsSupported(string code) => catalog.IsSupported(code);

    public Task<decimal> GetRateToPlnAsync(string currency, CancellationToken ct = default)
    {
        var info = catalog.Get(currency)
            ?? throw new UnsupportedCurrencyException(currency);

        return exchangeRateProvider.GetRateToPlnAsync(info.Code, ct);
    }
}
