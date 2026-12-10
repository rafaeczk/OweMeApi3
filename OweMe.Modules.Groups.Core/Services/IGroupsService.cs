using OweMe.Modules.Groups.Core.DTOs;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Groups.Core.Services;

internal interface IGroupsService
{
    Task<PagedResult<GroupDto>> GetMyGroupsAsync(AccountId currentAccountId, GroupsQueryDto query, CancellationToken ct = default);
    Task<GroupDto> GetGroupAsync(AccountId currentAccountId, GroupId groupId, CancellationToken ct = default);
    Task<GroupDto> GetDirectWithUserAsync(AccountId currentAccountId, AccountId targetAccountId, CancellationToken ct = default);
    Task<GroupDto> CreateGroupAsync(AccountId currentAccountId, CreateGroupDto dto, CancellationToken ct = default);
    Task<GroupDto> CreateDirectWithGhostAsync(AccountId currentAccountId, CreateDirectGhostGroupDto dto, CancellationToken ct = default);
    Task<GroupMemberDto> AddUserMemberAsync(AccountId currentAccountId, GroupId groupId, AddUserMemberDto dto, CancellationToken ct = default);
    Task<GroupMemberDto> AddGhostMemberAsync(AccountId currentAccountId, GroupId groupId, AddGhostMemberDto dto, CancellationToken ct = default);
    Task RemoveMemberAsync(AccountId currentAccountId, GroupId groupId, GroupMemberId memberId, CancellationToken ct = default);
    Task RenameGroupAsync(AccountId currentAccountId, GroupId groupId, RenameGroupDto dto, CancellationToken ct = default);
    Task ArchiveGroupAsync(AccountId currentAccountId, GroupId groupId, CancellationToken ct = default);
}
