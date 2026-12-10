using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Groups.Core.Entities;
using OweMe.Modules.Groups.Core.Repositories;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;
using OweMe.Shared.Abstractions.Queries;
using OweMe.Shared.Infrastructure.Queries;

namespace OweMe.Modules.Groups.Core.DAL.Repositories;

internal class GroupRepository(GroupsDbContext context) : IGroupRepository
{
    private readonly GroupsDbContext context = context;

    public Task<Group?> GetAsync(GroupId id, CancellationToken ct = default)
        => context.Groups
            .Include(g => g.Members)
                .ThenInclude(m => m.Account)
            .SingleOrDefaultAsync(g => g.Id == id, ct);

    public Task<Group?> GetDirectBetweenUsersAsync(AccountId accountAId, AccountId accountBId, CancellationToken ct = default)
    {
        var directType = new GroupType(GroupType.Direct);
        return context.Groups
            .Include(g => g.Members)
                .ThenInclude(m => m.Account)
            .SingleOrDefaultAsync(g =>
                g.Type == directType &&
                g.Members.Count == 2 &&
                g.Members.Any(m => m.AccountId == accountAId) &&
                g.Members.Any(m => m.AccountId == accountBId), ct);
    }

    public Task<Group?> GetDirectWithGhostAsync(AccountId accountId, string ghostName, CancellationToken ct = default)
    {
        var normalized = ghostName.Trim().ToLower();
        var directType = new GroupType(GroupType.Direct);
        return context.Groups
            .Include(g => g.Members)
                .ThenInclude(m => m.Account)
            .SingleOrDefaultAsync(g =>
                g.Type == directType &&
                g.Members.Count == 2 &&
                g.Members.Any(m => m.AccountId == accountId) &&
                g.Members.Any(m => m.AccountId == null && m.GhostName != null && m.GhostName.ToLower() == normalized), ct);
    }

    public Task<bool> IsMemberAsync(GroupId groupId, AccountId accountId, CancellationToken ct = default)
        => context.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.AccountId == accountId, ct);

    public async Task CreateAsync(Group group, CancellationToken ct = default)
        => await context.Groups.AddAsync(group, ct);

    public async Task<PagedResult<Group>> BrowseAsync(
        ISpecification<Group> specification,
        PaginationParams pagination,
        CancellationToken ct = default)
    {
        var baseQuery = context.Groups
            .Include(g => g.Members)
                .ThenInclude(m => m.Account)
            .AsNoTracking();

        var totalItems = await SpecificationEvaluator
            .GetCountQuery(baseQuery, specification)
            .CountAsync(ct);

        var items = await SpecificationEvaluator
            .GetQuery(baseQuery, specification)
            .ToListAsync(ct);

        return new PagedResult<Group>(items, totalItems, pagination);
    }
}
