using OweMe.Modules.Friends.Contracts.Events;
using OweMe.Modules.Friends.Core.Entities;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Time;

namespace OweMe.Modules.Friends.Core.Services;

internal sealed class FriendshipCreator(
    IFriendshipRepository friendshipRepository,
    IOutboxMessagesRepository outboxRepository,
    IClock clock)
{
    public async Task<(Friendship Friendship, bool AlreadyExisted)> CreateIfNotExistsAsync(
        AccountId firstAccountId,
        AccountId secondAccountId,
        CancellationToken ct = default)
    {
        var existing = await friendshipRepository.GetAsync(firstAccountId, secondAccountId, ct);
        if (existing is not null)
            return (existing, true);

        var friendship = Friendship.Create(firstAccountId, secondAccountId, clock.UtcNow());

        await friendshipRepository.CreateAsync(friendship, ct);
        await outboxRepository.CreateAsync(new FriendshipCreated(friendship.AccountAId, friendship.AccountBId, friendship.CreatedAt));

        return (friendship, false);
    }
}
