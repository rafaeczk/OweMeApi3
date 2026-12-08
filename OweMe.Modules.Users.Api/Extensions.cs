using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using OweMe.Modules.Accounts.Core;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("OweMe.Bootstrapper")]
namespace OweMe.Modules.Accounts.Api;

internal static class Extensions
{
    public static IServiceCollection AddAccountsModule(this IServiceCollection services)
    {
        services.AddCore();

        return services;
    }

    public static WebApplication UseAccountsModule(this WebApplication app)
    {
        return app;
    }
}
