using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OweMe.Modules.Friends.Contracts;
using OweMe.Modules.Friends.Contracts.Events;
using OweMe.Modules.Friends.Core.DAL;
using OweMe.Modules.Friends.Core.DAL.Repositories;
using OweMe.Modules.Friends.Core.Options;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Modules.Friends.Core.Services;
using OweMe.Shared.Infrastructure.Events;
using OweMe.Shared.Infrastructure.Messages;
using OweMe.Shared.Infrastructure.Postgres;

[assembly: InternalsVisibleTo("OweMe.Modules.Friends.Api")]
[assembly: InternalsVisibleTo("OweMe.Modules.Friends.Tests")]
namespace OweMe.Modules.Friends.Core;

public static class Extensions
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddPostgres<FriendsDbContext>();
        services.AddScoped<IFriendsUnitOfWork, FriendsUnitOfWork>();

        services.AddMediatRNotificationHandlers(typeof(ModuleMarker));
        services.AddMediatRRequestHandlers(typeof(ModuleMarker));

        services.AddSingleton(sp =>
        {
            var options = new QrInviteOptions();
            sp.GetService<IConfiguration>()?.GetSection("Friends:QrInvite").Bind(options);
            return options;
        });

        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IFriendshipRepository, FriendshipRepository>();
        services.AddScoped<IFriendInviteTokenRepository, FriendInviteTokenRepository>();
        services.AddScoped<IOutboxMessagesRepository, OutboxMessagesRepository>();

        services.AddHostedService(sp
            => new OutboxProcessorWorker<IOutboxMessagesRepository>(
                scopeFactory: sp.GetRequiredService<IServiceScopeFactory>(),
                moduleName: "Friends",
                typeMapping: new()
                {
                    { "FriendshipCreated", typeof(FriendshipCreated) },
                },
                logger: sp.GetRequiredService<ILogger<OutboxProcessorWorker<IOutboxMessagesRepository>>>()));

        services.AddTransient<IFriendsService, FriendsService>();
        services.AddTransient<IFriendsModuleApi, FriendsModuleApi>();

        services.AddMediatR(config => config.RegisterServicesFromAssemblyContaining<ModuleMarker>());

        return services;
    }
}

internal class ModuleMarker { }
