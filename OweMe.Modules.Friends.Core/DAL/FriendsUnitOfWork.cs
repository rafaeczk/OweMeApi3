using Microsoft.EntityFrameworkCore.Storage;
using OweMe.Modules.Friends.Core.Repositories;

namespace OweMe.Modules.Friends.Core.DAL;

internal class FriendsUnitOfWork(FriendsDbContext context) : IFriendsUnitOfWork
{
    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default)
        => context.Database.BeginTransactionAsync(ct);

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => context.SaveChangesAsync(ct);
}
