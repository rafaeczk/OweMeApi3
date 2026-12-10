using OweMe.Modules.Groups.Contracts;
using OweMe.Modules.Groups.Core.Repositories;

namespace OweMe.Modules.Groups.Core.Services;

internal class GroupsModuleApi(IGroupRepository groupRepository) : IGroupsModuleApi
{
    private readonly IGroupRepository groupRepository = groupRepository;

    public Task<bool> IsMemberAsync(Guid groupId, Guid accountId, CancellationToken ct = default)
        => groupRepository.IsMemberAsync(groupId, accountId, ct);

    public async Task<Guid?> GetDirectGroupIdAsync(Guid accountAId, Guid accountBId, CancellationToken ct = default)
    {
        var group = await groupRepository.GetDirectBetweenUsersAsync(accountAId, accountBId, ct);
        return group?.Id?.Value;
    }

    public async Task<GroupInfoDto?> GetGroupInfoAsync(Guid groupId, CancellationToken ct = default)
    {
        var group = await groupRepository.GetAsync(groupId, ct);
        if (group is null)
            return null;

        var members = group.Members
            .Select(m => new GroupMemberInfoDto(
                m.Id,
                m.AccountId?.Value,
                m.GhostName,
                m.Account?.DisplayName ?? m.GhostName))
            .ToList();

        return new GroupInfoDto(group.Id, group.ArchivedAt is not null, members);
    }
}
