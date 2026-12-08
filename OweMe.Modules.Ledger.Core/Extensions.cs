using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using OweMe.Modules.Ledger.Contracts;
using OweMe.Modules.Ledger.Core.DAL;
using OweMe.Modules.Ledger.Core.DAL.Repositories;
using OweMe.Modules.Ledger.Core.Repositories;
using OweMe.Modules.Ledger.Core.Services;
using OweMe.Shared.Infrastructure.Postgres;

[assembly: InternalsVisibleTo("OweMe.Modules.Ledger.Api")]
[assembly: InternalsVisibleTo("OweMe.Modules.Ledger.Tests")]
namespace OweMe.Modules.Ledger.Core;

public static class Extensions
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddPostgres<LedgerDbContext>();
        services.AddScoped<ILedgerUnitOfWork, LedgerUnitOfWork>();
        services.AddScoped<ILedgerRepository, LedgerRepository>();

        services.AddTransient<ILedgerService, LedgerService>();
        services.AddTransient<ILedgerModuleApi, LedgerModuleApi>();

        return services;
    }
}
