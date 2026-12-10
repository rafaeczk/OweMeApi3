using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Internal;
using OweMe.Modules.Currency.Api.Controllers;
using OweMe.Modules.Currency.Api.DTOs;
using OweMe.Modules.Currency.Contracts;
using OweMe.Modules.Currency.Contracts.Exceptions;
using OweMe.Modules.Currency.Core;
using OweMe.Modules.Currency.Core.Services;
using Xunit;

namespace OweMe.Modules.Currency.Tests;

public sealed class CurrencyTests
{
    [Fact]
    public void Catalog_ValidOptions_NormalizesAndFindsCurrencies()
    {
        var catalog = new CurrencyCatalog(CreateValidOptions());

        Assert.Equal(3, catalog.GetAll().Count);
        Assert.True(catalog.IsSupported("eur"));
        var jpy = catalog.Get(" jpy ");
        Assert.NotNull(jpy);
        Assert.Equal("JPY", jpy.Code);
        Assert.Equal(0, jpy.Decimals);
    }

    [Fact]
    public void Catalog_MissingPln_ThrowsInvalidOperationException()
    {
        var options = new CurrencyOptions
        {
            SupportedCurrencies =
            [
                new() { Code = "EUR", Name = "Euro", Symbol = "€", Decimals = 2 }
            ]
        };

        Assert.Throws<InvalidOperationException>(() => new CurrencyCatalog(options));
    }

    [Fact]
    public void Catalog_DuplicateCurrency_ThrowsInvalidOperationException()
    {
        var options = new CurrencyOptions
        {
            SupportedCurrencies =
            [
                new() { Code = "PLN", Name = "Polish Zloty", Symbol = "zł", Decimals = 2 },
                new() { Code = "pln", Name = "Duplicate", Symbol = "zł", Decimals = 2 }
            ]
        };

        Assert.Throws<InvalidOperationException>(() => new CurrencyCatalog(options));
    }

    [Fact]
    public async Task NbpProvider_CachesRateFor30Minutes_AndRefreshesAfterExpiration()
    {
        var clock = new FakeSystemClock(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
        using var cache = new MemoryCache(new MemoryCacheOptions { Clock = clock });
        var handler = new StubHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"rates":[{"mid":4.3210}]}""", Encoding.UTF8, "application/json")
            });

        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.nbp.pl/api/") };
        var provider = new NbpExchangeRateProvider(httpClient, CreateValidOptions(), cache);

        var first = await provider.GetRateToPlnAsync("EUR");
        clock.Advance(TimeSpan.FromMinutes(29));
        var second = await provider.GetRateToPlnAsync("eur");

        Assert.Equal(4.3210m, first);
        Assert.Equal(4.3210m, second);
        Assert.Equal(1, handler.CallCount);

        clock.Advance(TimeSpan.FromMinutes(2));
        var third = await provider.GetRateToPlnAsync("EUR");

        Assert.Equal(4.3210m, third);
        Assert.Equal(2, handler.CallCount);
    }

    [Fact]
    public async Task NbpProvider_DoesNotCacheFailures()
    {
        var clock = new FakeSystemClock(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
        using var cache = new MemoryCache(new MemoryCacheOptions { Clock = clock });
        var shouldFail = true;
        var handler = new StubHttpMessageHandler(_ =>
        {
            if (shouldFail)
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"rates":[{"mid":4.25}]}""", Encoding.UTF8, "application/json")
            };
        });

        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.nbp.pl/api/") };
        var provider = new NbpExchangeRateProvider(httpClient, CreateValidOptions(), cache);

        await Assert.ThrowsAsync<ExchangeRateUnavailableException>(() => provider.GetRateToPlnAsync("EUR"));

        shouldFail = false;
        var recovered = await provider.GetRateToPlnAsync("EUR");

        Assert.Equal(4.25m, recovered);
        Assert.Equal(2, handler.CallCount);
    }

    [Fact]
    public async Task NbpProvider_Pln_ReturnsOneWithoutHttpCall()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var handler = new StubHttpMessageHandler(_ => throw new InvalidOperationException("Should not call HTTP for PLN."));
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.nbp.pl/api/") };
        var provider = new NbpExchangeRateProvider(httpClient, CreateValidOptions(), cache);

        var rate = await provider.GetRateToPlnAsync("PLN");

        Assert.Equal(1m, rate);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task Controller_ReturnsSupportedCurrenciesAndRateOrNotFound()
    {
        var catalog = new CurrencyCatalog(CreateValidOptions());
        var clock = new FakeSystemClock(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
        using var cache = new MemoryCache(new MemoryCacheOptions { Clock = clock });
        var handler = new StubHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"rates":[{"mid":4.30}]}""", Encoding.UTF8, "application/json")
            });
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.nbp.pl/api/") };
        var provider = new NbpExchangeRateProvider(httpClient, CreateValidOptions(), cache);
        var moduleApi = new CurrencyModuleApi(catalog, provider);
        var controller = new CurrenciesController(moduleApi);

        var listResult = controller.GetSupportedCurrencies();
        var listOk = Assert.IsType<OkObjectResult>(listResult.Result);
        var currencies = Assert.IsAssignableFrom<IReadOnlyList<CurrencyDto>>(listOk.Value);
        Assert.Equal(3, currencies.Count);

        var rateResult = await controller.GetRateToPln("eur", CancellationToken.None);
        var rateOk = Assert.IsType<OkObjectResult>(rateResult.Result);
        var rateDto = Assert.IsType<CurrencyRateDto>(rateOk.Value);
        Assert.Equal("EUR", rateDto.Code);
        Assert.Equal(4.30m, rateDto.RateToPln);
        Assert.Equal("PLN", rateDto.TargetCurrency);

        var missingResult = await controller.GetRateToPln("XYZ", CancellationToken.None);
        Assert.IsType<NotFoundResult>(missingResult.Result);
    }

    private static CurrencyOptions CreateValidOptions() => new()
    {
        BaseUrl = "https://api.nbp.pl/api/",
        Table = "A",
        TimeoutSeconds = 10,
        CacheDurationMinutes = 30,
        SupportedCurrencies =
        [
            new() { Code = "PLN", Name = "Polish Zloty", Symbol = "zł", Decimals = 2 },
            new() { Code = "EUR", Name = "Euro", Symbol = "€", Decimals = 2 },
            new() { Code = "JPY", Name = "Japanese Yen", Symbol = "¥", Decimals = 0 }
        ]
    };

    private sealed class FakeSystemClock(DateTimeOffset utcNow) : ISystemClock
    {
        public DateTimeOffset UtcNow { get; private set; } = utcNow;
        public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(responder(request));
        }
    }
}
