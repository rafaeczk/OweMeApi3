using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using OweMe.Modules.Ledger.Core;

[assembly: InternalsVisibleTo("OweMe.Bootstrapper")]
[assembly: InternalsVisibleTo("OweMe.Modules.Ledger.Tests")]
namespace OweMe.Modules.Ledger.Api;

internal static class Extensions
{
    public static IServiceCollection AddLedgerModule(this IServiceCollection services)
    {
        services.AddCore();

        return services;
    }

    public static WebApplication UseLedgerModule(this WebApplication app)
    {
        return app;
    }
}
