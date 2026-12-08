namespace OweMe.Shared.Infrastructure.Currency;

public class CurrencyOptions
{
    public string BaseUrl { get; set; } = "https://api.nbp.pl/api/";
    public string Table { get; set; } = "A";
    public int TimeoutSeconds { get; set; } = 10;
}
