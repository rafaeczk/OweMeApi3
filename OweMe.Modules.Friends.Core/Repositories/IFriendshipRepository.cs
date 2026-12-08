using OweMe.Modules.Friends.Core.Entities;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;
using OweMe.Shared.Abstractions.Queries;

namespace OweMe.Modules.Friends.Core.Repositories;

internal interface IFriendshipRepository
{
    Task<bool> ExistsAsync(AccountId accountAId, AccountId accountBId, CancellationToken ct = default);
    Task<Friendship?> GetAsync(AccountId accountAId, AccountId accountBId, CancellationToken ct = default);
    Task CreateAsync(Friendship friendship, CancellationToken ct = default);
    Task<PagedResult<Friendship>> BrowseAsync(ISpecification<Friendship> specification, PaginationParams pagination, CancellationToken ct = default);
}
