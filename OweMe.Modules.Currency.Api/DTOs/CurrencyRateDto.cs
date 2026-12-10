namespace OweMe.Modules.Currency.Api.DTOs;

public sealed record CurrencyRateDto(string Code, decimal RateToPln, string TargetCurrency);
