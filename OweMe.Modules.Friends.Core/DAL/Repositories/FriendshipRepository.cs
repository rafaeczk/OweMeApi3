using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Friends.Core.Entities;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;
using OweMe.Shared.Abstractions.Queries;
using OweMe.Shared.Infrastructure.Queries;

namespace OweMe.Modules.Friends.Core.DAL.Repositories;

internal class FriendshipRepository(FriendsDbContext context) : IFriendshipRepository
{
    private readonly FriendsDbContext context = context;

    public Task<bool> ExistsAsync(AccountId accountAId, AccountId accountBId, CancellationToken ct = default)
    {
        var (a, b) = Friendship.NormalizePair(accountAId, accountBId);
        return context.Friendships.AnyAsync(f => f.AccountAId == a && f.AccountBId == b, ct);
    }

    public Task<Friendship?> GetAsync(AccountId accountAId, AccountId accountBId, CancellationToken ct = default)
    {
        var (a, b) = Friendship.NormalizePair(accountAId, accountBId);
        return context.Friendships.SingleOrDefaultAsync(f => f.AccountAId == a && f.AccountBId == b, ct);
    }

    public async Task CreateAsync(Friendship friendship, CancellationToken ct = default)
        => await context.Friendships.AddAsync(friendship, ct);

    public async Task<PagedResult<Friendship>> BrowseAsync(
        ISpecification<Friendship> specification,
        PaginationParams pagination,
        CancellationToken ct = default)
    {
        var baseQuery = context.Friendships.AsNoTracking();

        var totalItems = await SpecificationEvaluator
            .GetCountQuery(baseQuery, specification)
            .CountAsync(ct);

        var items = await SpecificationEvaluator
            .GetQuery(baseQuery, specification)
            .ToListAsync(ct);

        return new PagedResult<Friendship>(items, totalItems, pagination);
    }
}
