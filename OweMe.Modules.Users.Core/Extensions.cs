using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OweMe.Modules.Accounts.Contracts.Events;
using OweMe.Modules.Accounts.Core.DAL;
using OweMe.Modules.Accounts.Core.DAL.Repositories;
using OweMe.Modules.Accounts.Core.Entities;
using OweMe.Modules.Accounts.Core.Repositories;
using OweMe.Modules.Accounts.Core.Services;
using OweMe.Shared.Infrastructure.Events;
using OweMe.Shared.Infrastructure.Messages;
using OweMe.Shared.Infrastructure.Postgres;

namespace OweMe.Modules.Accounts.Core;

public static class Extensions
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddPostgres<AccountDbContext>();
        services.AddScoped<IAccountUnitOfWork, AccountUnitOfWork>();

        services.AddMediatRNotificationHandlers(typeof(ModuleMarker));
        services.AddMediatRRequestHandlers(typeof(ModuleMarker));

        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IOutboxMessagesRepository, OutboxMessagesRepository>();

        services.AddHostedService(sp
            => new OutboxProcessorWorker<IOutboxMessagesRepository>(
                scopeFactory: sp.GetRequiredService<IServiceScopeFactory>(),
                moduleName: "Accounts",
                typeMapping: new()
                {
                    { nameof(AccountCreated), typeof(AccountCreated) },
                    { nameof(AccountProfileUpdated), typeof(AccountProfileUpdated) },
                },
                logger: sp.GetRequiredService<ILogger<OutboxProcessorWorker<IOutboxMessagesRepository>>>()));

        services.AddTransient<IIdentityService, IdentityService>();

        services.AddSingleton<IPasswordHasher<Account>, PasswordHasher<Account>>();

        services.AddMediatR(config => config.RegisterServicesFromAssemblyContaining<ModuleMarker>());

        return services;
    }
}

internal class ModuleMarker { }
