namespace OweMe.Modules.Currency.Contracts;

public interface ICurrencyModuleApi
{
    IReadOnlyList<CurrencyDto> GetSupportedCurrencies();
    CurrencyDto? GetCurrency(string code);
    bool IsSupported(string code);
    Task<decimal> GetRateToPlnAsync(string currency, CancellationToken ct = default);
}
