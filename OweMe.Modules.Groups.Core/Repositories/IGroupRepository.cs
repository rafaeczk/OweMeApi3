using OweMe.Modules.Groups.Core.Entities;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;
using OweMe.Shared.Abstractions.Queries;

namespace OweMe.Modules.Groups.Core.Repositories;

internal interface IGroupRepository
{
    Task<Group?> GetAsync(GroupId id, CancellationToken ct = default);
    Task<Group?> GetDirectBetweenUsersAsync(AccountId accountAId, AccountId accountBId, CancellationToken ct = default);
    Task<Group?> GetDirectWithGhostAsync(AccountId accountId, string ghostName, CancellationToken ct = default);
    Task<bool> IsMemberAsync(GroupId groupId, AccountId accountId, CancellationToken ct = default);
    Task CreateAsync(Group group, CancellationToken ct = default);
    Task<PagedResult<Group>> BrowseAsync(ISpecification<Group> specification, PaginationParams pagination, CancellationToken ct = default);
}
