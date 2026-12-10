using OweMe.Modules.Friends.Core.DTOs;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Modules.Friends.Core.Specifications;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Messages;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Friends.Core.Queries;

internal record GetFriendsQuery(AccountId CurrentAccountId, FriendsQueryDto Query) : IMessage<PagedResult<FriendDto>>;

internal sealed class GetFriendsQueryHandler(
    IFriendshipRepository friendshipRepository) : IMessageHandler<GetFriendsQuery, PagedResult<FriendDto>>
{
    public async Task<PagedResult<FriendDto>> HandleAsync(GetFriendsQuery message, CancellationToken ct)
    {
        var pageNumber = Math.Max(message.Query.PageNumber ?? 1, 1);
        var pageSize = Math.Clamp(message.Query.PageSize ?? 10, 1, 100);
        var pagination = new PaginationParams(pageNumber, pageSize);

        var specification = new FriendsSpecification(message.CurrentAccountId, message.Query, pagination);
        var result = await friendshipRepository.BrowseAsync(specification, pagination, ct);

        var items = result.Items.Select(f =>
        {
            var friend = f.GetFriendAccount(message.CurrentAccountId);
            return new FriendDto(friend.Id, friend.Email, friend.DisplayName, f.DirectGroupId?.Value, f.CreatedAt);
        }).ToList();

        return new PagedResult<FriendDto>
        {
            Items = items,
            CurrentPage = result.CurrentPage,
            TotalPages = result.TotalPages
        };
    }
}
