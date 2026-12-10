using OweMe.Modules.Currency.Contracts;

namespace OweMe.Modules.Currency.Core.Services;

internal interface ICurrencyCatalog
{
    IReadOnlyList<CurrencyDto> GetAll();
    CurrencyDto? Get(string code);
    bool IsSupported(string code);
}
