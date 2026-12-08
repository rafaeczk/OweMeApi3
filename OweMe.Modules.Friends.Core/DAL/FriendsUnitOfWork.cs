using OweMe.Modules.Friends.Core.Repositories;

namespace OweMe.Modules.Friends.Core.DAL;

internal class FriendsUnitOfWork(FriendsDbContext context) : IFriendsUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        return context.SaveChangesAsync(ct);
    }
}
