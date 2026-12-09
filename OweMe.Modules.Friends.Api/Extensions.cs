using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using OweMe.Modules.Friends.Core;

[assembly: InternalsVisibleTo("OweMe.Bootstrapper")]
[assembly: InternalsVisibleTo("OweMe.Modules.Friends.Tests")]
namespace OweMe.Modules.Friends.Api;

internal static class Extensions
{
    public static IServiceCollection AddFriendsModule(this IServiceCollection services)
    {
        services.AddCore();

        return services;
    }

    public static WebApplication UseFriendsModule(this WebApplication app)
    {
        return app;
    }
}
