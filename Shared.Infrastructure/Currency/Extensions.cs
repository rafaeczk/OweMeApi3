using Microsoft.Extensions.DependencyInjection;
using OweMe.Shared.Abstractions.Currency;

namespace OweMe.Shared.Infrastructure.Currency;

internal static class Extensions
{
    public static IServiceCollection AddCurrency(this IServiceCollection services)
    {
        var options = services.GetOptions<CurrencyOptions>("Currency");
        services.AddSingleton(options);

        services.AddHttpClient<IExchangeRateProvider, NbpExchangeRateProvider>(client =>
        {
            var baseUrl = string.IsNullOrWhiteSpace(options.BaseUrl)
                ? "https://api.nbp.pl/api/"
                : options.BaseUrl.TrimEnd('/') + "/";
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds > 0 ? options.TimeoutSeconds : 10);
        });

        return services;
    }
}
