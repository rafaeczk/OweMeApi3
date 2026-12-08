namespace OweMe.Shared.Abstractions.Currency;

public interface IExchangeRateProvider
{
    Task<decimal> GetRateToPlnAsync(string currency, CancellationToken ct = default);
}
