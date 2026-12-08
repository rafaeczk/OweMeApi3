using OweMe.Modules.Friends.Core.DTOs;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Friends.Core.Services;

internal interface IFriendsService
{
    Task<FriendDto> AddFriendByEmailAsync(AccountId currentAccountId, string email, CancellationToken ct = default);
    Task<PagedResult<FriendDto>> GetFriendsAsync(AccountId currentAccountId, FriendsQueryDto query, CancellationToken ct = default);
}
