namespace OweMe.Modules.Currency.Core;

internal sealed class CurrencyOptions
{
    public string BaseUrl { get; set; } = "https://api.nbp.pl/api/";
    public string Table { get; set; } = "A";
    public int TimeoutSeconds { get; set; } = 10;
    public int CacheDurationMinutes { get; set; } = 30;
    public List<CurrencyDefinitionOptions> SupportedCurrencies { get; set; } = [];
}

internal sealed class CurrencyDefinitionOptions
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public int Decimals { get; set; }
}
