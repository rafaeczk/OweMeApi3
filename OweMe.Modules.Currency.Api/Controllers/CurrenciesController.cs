using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OweMe.Modules.Currency.Api.DTOs;
using OweMe.Modules.Currency.Contracts;

namespace OweMe.Modules.Currency.Api.Controllers;

[AllowAnonymous]
internal class CurrenciesController(ICurrencyModuleApi currencyModuleApi) : BaseController
{
    private readonly ICurrencyModuleApi currencyModuleApi = currencyModuleApi;

    [HttpGet]
    public ActionResult<IReadOnlyList<CurrencyDto>> GetSupportedCurrencies()
        => Ok(currencyModuleApi.GetSupportedCurrencies());

    [HttpGet("{code}/rate")]
    public async Task<ActionResult<CurrencyRateDto>> GetRateToPln(string code, CancellationToken ct)
    {
        var currency = currencyModuleApi.GetCurrency(code);
        if (currency is null)
            return NotFound();

        var rate = await currencyModuleApi.GetRateToPlnAsync(currency.Code, ct);
        return Ok(new CurrencyRateDto(currency.Code, rate, "PLN"));
    }
}
