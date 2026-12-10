namespace OweMe.Modules.Currency.Core.Services;

internal interface IExchangeRateProvider
{
    Task<decimal> GetRateToPlnAsync(string currency, CancellationToken ct = default);
}
