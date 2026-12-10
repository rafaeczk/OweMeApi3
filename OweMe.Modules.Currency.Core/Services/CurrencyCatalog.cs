using OweMe.Modules.Currency.Contracts;

namespace OweMe.Modules.Currency.Core.Services;

internal sealed class CurrencyCatalog : ICurrencyCatalog
{
    private readonly IReadOnlyList<CurrencyDto> ordered;
    private readonly Dictionary<string, CurrencyDto> byCode;

    public CurrencyCatalog(CurrencyOptions options)
    {
        if (options.SupportedCurrencies is null || options.SupportedCurrencies.Count == 0)
            throw new InvalidOperationException("Currency:SupportedCurrencies must contain at least PLN.");

        var list = new List<CurrencyDto>(options.SupportedCurrencies.Count);
        var map = new Dictionary<string, CurrencyDto>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in options.SupportedCurrencies)
        {
            if (string.IsNullOrWhiteSpace(item.Code))
                throw new InvalidOperationException("Currency code in Currency:SupportedCurrencies cannot be empty.");

            var code = item.Code.Trim().ToUpperInvariant();
            if (code.Length != 3 || !code.All(c => c is >= 'A' and <= 'Z'))
                throw new InvalidOperationException($"Currency code '{item.Code}' must be a 3-letter ISO code.");

            if (string.IsNullOrWhiteSpace(item.Name))
                throw new InvalidOperationException($"Currency name for '{code}' cannot be empty.");

            if (string.IsNullOrWhiteSpace(item.Symbol))
                throw new InvalidOperationException($"Currency symbol for '{code}' cannot be empty.");

            if (item.Decimals < 0 || item.Decimals > 6)
                throw new InvalidOperationException($"Currency decimals for '{code}' must be between 0 and 6.");

            var dto = new CurrencyDto(code, item.Name.Trim(), item.Symbol.Trim(), item.Decimals);
            if (!map.TryAdd(code, dto))
                throw new InvalidOperationException($"Duplicate currency code '{code}' in Currency:SupportedCurrencies.");

            list.Add(dto);
        }

        if (!map.TryGetValue("PLN", out var pln) || pln.Decimals != 2)
            throw new InvalidOperationException("Currency:SupportedCurrencies must include 'PLN' with Decimals = 2.");

        ordered = list;
        byCode = map;
    }

    public IReadOnlyList<CurrencyDto> GetAll() => ordered;

    public CurrencyDto? Get(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return null;

        return byCode.GetValueOrDefault(code.Trim());
    }

    public bool IsSupported(string code) => Get(code) is not null;
}
