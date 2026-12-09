using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OweMe.Modules.Groups.Contracts;
using OweMe.Modules.Groups.Contracts.Events;
using OweMe.Modules.Groups.Core.DAL;
using OweMe.Modules.Groups.Core.DAL.Repositories;
using OweMe.Modules.Groups.Core.Repositories;
using OweMe.Modules.Groups.Core.Services;
using OweMe.Shared.Infrastructure.Events;
using OweMe.Shared.Infrastructure.Messages;
using OweMe.Shared.Infrastructure.Postgres;

[assembly: InternalsVisibleTo("OweMe.Modules.Groups.Api")]
[assembly: InternalsVisibleTo("OweMe.Modules.Friends.Tests")]
namespace OweMe.Modules.Groups.Core;

public static class Extensions
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddPostgres<GroupsDbContext>();
        services.AddScoped<IGroupsUnitOfWork, GroupsUnitOfWork>();

        services.AddMediatRNotificationHandlers(typeof(ModuleMarker));
        services.AddMediatRRequestHandlers(typeof(ModuleMarker));

        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<IOutboxMessagesRepository, OutboxMessagesRepository>();

        services.AddHostedService(sp
            => new OutboxProcessorWorker<IOutboxMessagesRepository>(
                scopeFactory: sp.GetRequiredService<IServiceScopeFactory>(),
                moduleName: "Groups",
                typeMapping: new()
                {
                    { nameof(GroupCreated), typeof(GroupCreated) },
                    { nameof(DirectGroupCreated), typeof(DirectGroupCreated) },
                    { nameof(GroupMemberAdded), typeof(GroupMemberAdded) },
                },
                logger: sp.GetRequiredService<ILogger<OutboxProcessorWorker<IOutboxMessagesRepository>>>()));

        services.AddTransient<IGroupsService, GroupsService>();
        services.AddTransient<IGroupsModuleApi, GroupsModuleApi>();

        services.AddMediatR(config => config.RegisterServicesFromAssemblyContaining<ModuleMarker>());

        return services;
    }
}

internal class ModuleMarker { }
