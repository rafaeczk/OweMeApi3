namespace OweMe.Modules.Groups.Contracts;

public interface IGroupsModuleApi
{
    Task<bool> IsMemberAsync(Guid groupId, Guid accountId, CancellationToken ct = default);
    Task<Guid?> GetDirectGroupIdAsync(Guid accountAId, Guid accountBId, CancellationToken ct = default);
    Task<GroupInfoDto?> GetGroupInfoAsync(Guid groupId, CancellationToken ct = default);
}

public record GroupInfoDto(Guid Id, bool IsArchived, IReadOnlyList<GroupMemberInfoDto> Members);

public record GroupMemberInfoDto(Guid MemberId, Guid? AccountId, string? GhostName, string? DisplayName = null);
