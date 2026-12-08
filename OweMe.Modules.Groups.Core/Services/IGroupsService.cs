using OweMe.Modules.Groups.Core.DTOs;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Groups.Core.Services;

internal interface IGroupsService
{
    Task<PagedResult<GroupDto>> GetMyGroupsAsync(AccountId currentAccountId, GroupsQueryDto query, CancellationToken ct = default);
    Task<GroupDto> GetGroupAsync(AccountId currentAccountId, Guid groupId, CancellationToken ct = default);
    Task<GroupDto> GetDirectWithUserAsync(AccountId currentAccountId, AccountId targetAccountId, CancellationToken ct = default);
    Task<GroupDto> CreateGroupAsync(AccountId currentAccountId, CreateGroupDto dto, CancellationToken ct = default);
    Task<GroupDto> CreateDirectWithGhostAsync(AccountId currentAccountId, CreateDirectGhostGroupDto dto, CancellationToken ct = default);
    Task<GroupMemberDto> AddUserMemberAsync(AccountId currentAccountId, Guid groupId, AddUserMemberDto dto, CancellationToken ct = default);
    Task<GroupMemberDto> AddGhostMemberAsync(AccountId currentAccountId, Guid groupId, AddGhostMemberDto dto, CancellationToken ct = default);
    Task RemoveMemberAsync(AccountId currentAccountId, Guid groupId, Guid memberId, CancellationToken ct = default);
    Task RenameGroupAsync(AccountId currentAccountId, Guid groupId, RenameGroupDto dto, CancellationToken ct = default);
    Task ArchiveGroupAsync(AccountId currentAccountId, Guid groupId, CancellationToken ct = default);
}
