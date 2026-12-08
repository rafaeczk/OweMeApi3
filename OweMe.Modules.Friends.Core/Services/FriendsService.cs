using OweMe.Modules.Friends.Contracts.Events;
using OweMe.Modules.Friends.Core.DTOs;
using OweMe.Modules.Friends.Core.Entities;
using OweMe.Modules.Friends.Core.Exceptions;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Modules.Friends.Core.Specifications;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;
using OweMe.Shared.Abstractions.Time;

namespace OweMe.Modules.Friends.Core.Services;

internal class FriendsService(
    IAccountRepository accountRepository,
    IFriendshipRepository friendshipRepository,
    IOutboxMessagesRepository outboxRepository,
    IFriendsUnitOfWork unitOfWork,
    IClock clock) : IFriendsService
{
    private readonly IAccountRepository accountRepository = accountRepository;
    private readonly IFriendshipRepository friendshipRepository = friendshipRepository;
    private readonly IOutboxMessagesRepository outboxRepository = outboxRepository;
    private readonly IFriendsUnitOfWork unitOfWork = unitOfWork;
    private readonly IClock clock = clock;

    public async Task<FriendDto> AddFriendByEmailAsync(AccountId currentAccountId, string email, CancellationToken ct = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var targetAccount = await accountRepository.GetByEmailAsync(normalizedEmail, ct);

        if (targetAccount is null)
            throw new FriendAccountNotFoundException();

        if (targetAccount.Id == currentAccountId)
            throw new CannotAddSelfAsFriendException();

        if (await friendshipRepository.ExistsAsync(currentAccountId, targetAccount.Id, ct))
            throw new AlreadyFriendsException();

        var friendship = Friendship.Create(currentAccountId, targetAccount.Id, clock.UtcNow());

        await friendshipRepository.CreateAsync(friendship, ct);
        await outboxRepository.CreateAsync(new FriendshipCreated(friendship.AccountAId, friendship.AccountBId, friendship.CreatedAt));

        await unitOfWork.SaveChangesAsync(ct);

        return new FriendDto(
            targetAccount.Id,
            targetAccount.Email,
            targetAccount.DisplayName,
            friendship.DirectGroupId,
            friendship.CreatedAt);
    }

    public async Task<PagedResult<FriendDto>> GetFriendsAsync(AccountId currentAccountId, FriendsQueryDto query, CancellationToken ct = default)
    {
        var pageNumber = Math.Max(query.PageNumber ?? 1, 1);
        var pageSize = Math.Clamp(query.PageSize ?? 10, 1, 100);
        var pagination = new PaginationParams(pageNumber, pageSize);

        var specification = new FriendsSpecification(currentAccountId, query, pagination);
        var result = await friendshipRepository.BrowseAsync(specification, pagination, ct);

        var items = result.Items.Select(f =>
        {
            var friend = f.GetFriendAccount(currentAccountId);
            return new FriendDto(friend.Id, friend.Email, friend.DisplayName, f.DirectGroupId, f.CreatedAt);
        }).ToList();

        return new PagedResult<FriendDto>
        {
            Items = items,
            CurrentPage = result.CurrentPage,
            TotalPages = result.TotalPages
        };
    }
}
