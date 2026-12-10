using OweMe.Modules.Groups.Contracts.Events;
using OweMe.Modules.Groups.Core.DTOs;
using OweMe.Modules.Groups.Core.Entities;
using OweMe.Modules.Groups.Core.Exceptions;
using OweMe.Modules.Groups.Core.Repositories;
using OweMe.Modules.Groups.Core.Specifications;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;
using OweMe.Shared.Abstractions.Time;

namespace OweMe.Modules.Groups.Core.Services;

internal class GroupsService(
    IGroupRepository groupRepository,
    IAccountRepository accountRepository,
    IOutboxMessagesRepository outboxRepository,
    IGroupsUnitOfWork unitOfWork,
    IClock clock) : IGroupsService
{
    private readonly IGroupRepository groupRepository = groupRepository;
    private readonly IAccountRepository accountRepository = accountRepository;
    private readonly IOutboxMessagesRepository outboxRepository = outboxRepository;
    private readonly IGroupsUnitOfWork unitOfWork = unitOfWork;
    private readonly IClock clock = clock;

    public async Task<PagedResult<GroupDto>> GetMyGroupsAsync(AccountId currentAccountId, GroupsQueryDto query, CancellationToken ct = default)
    {
        var pageNumber = Math.Max(query.PageNumber ?? 1, 1);
        var pageSize = Math.Clamp(query.PageSize ?? 10, 1, 100);
        var pagination = new PaginationParams(pageNumber, pageSize);

        var specification = new GroupsSpecification(currentAccountId, query, pagination);
        var result = await groupRepository.BrowseAsync(specification, pagination, ct);

        return new PagedResult<GroupDto>
        {
            Items = result.Items.Select(g => MapGroup(g)).ToList(),
            CurrentPage = result.CurrentPage,
            TotalPages = result.TotalPages
        };
    }

    public async Task<GroupDto> GetGroupAsync(AccountId currentAccountId, GroupId groupId, CancellationToken ct = default)
    {
        var group = await GetAuthorizedGroupAsync(currentAccountId, groupId, ct);
        return MapGroup(group);
    }

    public async Task<GroupDto> GetDirectWithUserAsync(AccountId currentAccountId, AccountId targetAccountId, CancellationToken ct = default)
    {
        var group = await groupRepository.GetDirectBetweenUsersAsync(currentAccountId, targetAccountId, ct)
            ?? throw new GroupNotFoundException();

        return MapGroup(group);
    }

    public async Task<GroupDto> CreateGroupAsync(AccountId currentAccountId, CreateGroupDto dto, CancellationToken ct = default)
    {
        var creator = await accountRepository.GetAsync(currentAccountId, ct)
            ?? throw new AccountNotFoundException();

        var now = clock.UtcNow();
        var group = Group.CreateGroup(dto.Name, currentAccountId, now);

        var accountsById = new Dictionary<Guid, Account> { [creator.Id.Value] = creator };

        if (dto.MemberAccountIds is { Count: > 0 })
        {
            var requestedIds = dto.MemberAccountIds
                .Where(id => id != currentAccountId.Value)
                .Distinct()
                .Select(id => (AccountId)id)
                .ToList();

            if (requestedIds.Count > 0)
            {
                var accounts = await accountRepository.GetByIdsAsync(requestedIds, ct);
                if (accounts.Count != requestedIds.Count)
                    throw new AccountNotFoundException();

                foreach (var account in accounts)
                {
                    accountsById[account.Id.Value] = account;
                    group.AddUserMember(account.Id, currentAccountId, now);
                }
            }
        }

        if (dto.GhostNames is { Count: > 0 })
        {
            foreach (var ghostName in dto.GhostNames)
                group.AddGhostMember(ghostName, currentAccountId, now);
        }

        await groupRepository.CreateAsync(group, ct);
        await outboxRepository.CreateAsync(new GroupCreated(group.Id, "GROUP", group.Name, currentAccountId, group.CreatedAt));
        await unitOfWork.SaveChangesAsync(ct);

        return MapGroup(group, accountsById);
    }

    public async Task<GroupDto> CreateDirectWithGhostAsync(AccountId currentAccountId, CreateDirectGhostGroupDto dto, CancellationToken ct = default)
    {
        var creator = await accountRepository.GetAsync(currentAccountId, ct)
            ?? throw new AccountNotFoundException();

        var existing = await groupRepository.GetDirectWithGhostAsync(currentAccountId, dto.GhostName, ct);
        if (existing is not null)
            throw new DirectGroupAlreadyExistsException();

        var now = clock.UtcNow();
        var group = Group.CreateDirectWithGhost(currentAccountId, dto.GhostName, now);

        await groupRepository.CreateAsync(group, ct);
        await outboxRepository.CreateAsync(new GroupCreated(group.Id, "DIRECT", null, currentAccountId, group.CreatedAt));
        await unitOfWork.SaveChangesAsync(ct);

        return MapGroup(group, new Dictionary<Guid, Account> { [creator.Id.Value] = creator });
    }

    public async Task<GroupMemberDto> AddUserMemberAsync(AccountId currentAccountId, GroupId groupId, AddUserMemberDto dto, CancellationToken ct = default)
    {
        var group = await GetAuthorizedGroupAsync(currentAccountId, groupId, ct);

        var targetAccount = await accountRepository.GetAsync(dto.AccountId, ct)
            ?? throw new AccountNotFoundException();

        var now = clock.UtcNow();
        var member = group.AddUserMember(targetAccount.Id, currentAccountId, now);

        await outboxRepository.CreateAsync(new GroupMemberAdded(group.Id, member.Id, targetAccount.Id, null, currentAccountId, now));
        await unitOfWork.SaveChangesAsync(ct);

        return MapMember(member, targetAccount);
    }

    public async Task<GroupMemberDto> AddGhostMemberAsync(AccountId currentAccountId, GroupId groupId, AddGhostMemberDto dto, CancellationToken ct = default)
    {
        var group = await GetAuthorizedGroupAsync(currentAccountId, groupId, ct);

        var now = clock.UtcNow();
        var member = group.AddGhostMember(dto.GhostName, currentAccountId, now);

        await outboxRepository.CreateAsync(new GroupMemberAdded(group.Id, member.Id, null, member.GhostName, currentAccountId, now));
        await unitOfWork.SaveChangesAsync(ct);

        return MapMember(member);
    }

    public async Task RemoveMemberAsync(AccountId currentAccountId, GroupId groupId, GroupMemberId memberId, CancellationToken ct = default)
    {
        var group = await GetAuthorizedGroupAsync(currentAccountId, groupId, ct);
        group.RemoveMember(memberId);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task RenameGroupAsync(AccountId currentAccountId, GroupId groupId, RenameGroupDto dto, CancellationToken ct = default)
    {
        var group = await GetAuthorizedGroupAsync(currentAccountId, groupId, ct);
        group.Rename(dto.Name);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public async Task ArchiveGroupAsync(AccountId currentAccountId, GroupId groupId, CancellationToken ct = default)
    {
        var group = await GetAuthorizedGroupAsync(currentAccountId, groupId, ct);
        group.Archive(clock.UtcNow());
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<Group> GetAuthorizedGroupAsync(AccountId currentAccountId, GroupId groupId, CancellationToken ct)
    {
        var group = await groupRepository.GetAsync(groupId, ct)
            ?? throw new GroupNotFoundException();

        if (!group.IsMember(currentAccountId))
            throw new NotGroupMemberException();

        return group;
    }

    private static GroupDto MapGroup(Group group, IReadOnlyDictionary<Guid, Account>? accountsById = null)
    {
        var members = group.Members
            .Select(m =>
            {
                Account? account = m.Account;
                if (account is null && m.AccountId is not null && accountsById is not null)
                    accountsById.TryGetValue(m.AccountId.Value, out account);

                return MapMember(m, account);
            })
            .ToList();

        return new GroupDto(
            group.Id,
            group.Type.Value,
            group.Name,
            group.CreatedAt,
            group.ArchivedAt,
            members);
    }

    private static GroupMemberDto MapMember(GroupMember member, Account? account = null)
    {
        var resolvedAccount = account ?? member.Account;
        return new GroupMemberDto(
            member.Id,
            member.AccountId?.Value,
            resolvedAccount?.DisplayName,
            resolvedAccount?.Email,
            member.GhostName,
            member.IsGhost,
            member.AddedBy.Value,
            member.AddedAt);
    }
}
