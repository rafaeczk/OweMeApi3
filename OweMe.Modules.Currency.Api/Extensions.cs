using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using OweMe.Modules.Currency.Core;

[assembly: InternalsVisibleTo("OweMe.Bootstrapper")]
[assembly: InternalsVisibleTo("OweMe.Modules.Currency.Tests")]
namespace OweMe.Modules.Currency.Api;

internal static class Extensions
{
    public static IServiceCollection AddCurrencyModule(this IServiceCollection services)
    {
        services.AddCore();

        return services;
    }

    public static WebApplication UseCurrencyModule(this WebApplication app)
    {
        return app;
    }
}
