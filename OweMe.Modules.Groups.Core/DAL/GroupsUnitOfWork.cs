using OweMe.Modules.Groups.Core.Repositories;

namespace OweMe.Modules.Groups.Core.DAL;

internal class GroupsUnitOfWork(GroupsDbContext context) : IGroupsUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => context.SaveChangesAsync(ct);
}
