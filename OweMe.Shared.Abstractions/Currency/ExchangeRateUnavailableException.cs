using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Shared.Abstractions.Currency;

public sealed class ExchangeRateUnavailableException(string currency, string? reason = null)
    : BaseException(string.IsNullOrWhiteSpace(reason)
        ? $"Could not retrieve exchange rate for currency '{currency}'."
        : $"Could not retrieve exchange rate for currency '{currency}': {reason}")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.BadGateway;
}
