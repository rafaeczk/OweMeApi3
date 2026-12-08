namespace OweMe.Modules.Groups.Core.Repositories;

internal interface IGroupsUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
