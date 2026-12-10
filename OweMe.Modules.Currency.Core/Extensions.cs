using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using OweMe.Modules.Currency.Contracts;
using OweMe.Modules.Currency.Core.Services;
using OweMe.Shared.Infrastructure;

[assembly: InternalsVisibleTo("OweMe.Modules.Currency.Api")]
[assembly: InternalsVisibleTo("OweMe.Modules.Currency.Tests")]
namespace OweMe.Modules.Currency.Core;

public static class Extensions
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        var options = services.GetOptions<CurrencyOptions>("Currency");
        var catalog = new CurrencyCatalog(options);

        services.AddSingleton(options);
        services.AddSingleton<ICurrencyCatalog>(catalog);
        services.AddMemoryCache();

        services.AddHttpClient<IExchangeRateProvider, NbpExchangeRateProvider>(client =>
        {
            var baseUrl = string.IsNullOrWhiteSpace(options.BaseUrl)
                ? "https://api.nbp.pl/api/"
                : options.BaseUrl.TrimEnd('/') + "/";
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds > 0 ? options.TimeoutSeconds : 10);
        });

        services.AddTransient<ICurrencyModuleApi, CurrencyModuleApi>();

        return services;
    }
}
