using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using OweMe.Modules.Groups.Core;

[assembly: InternalsVisibleTo("OweMe.Bootstrapper")]
namespace OweMe.Modules.Groups.Api;

internal static class Extensions
{
    public static IServiceCollection AddGroupsModule(this IServiceCollection services)
    {
        services.AddCore();

        return services;
    }

    public static WebApplication UseGroupsModule(this WebApplication app)
    {
        return app;
    }
}
