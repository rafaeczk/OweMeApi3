using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Modules.Groups.Contracts.Events;
using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Friends.Core.Events.External;

internal class DirectGroupCreatedHandler(
    IFriendshipRepository friendshipRepository,
    IFriendsUnitOfWork unitOfWork) : IIntegrationEventHandler<DirectGroupCreated>
{
    private readonly IFriendshipRepository friendshipRepository = friendshipRepository;
    private readonly IFriendsUnitOfWork unitOfWork = unitOfWork;

    public async Task HandleAsync(DirectGroupCreated message, CancellationToken ct)
    {
        var friendship = await friendshipRepository.GetAsync(message.AccountAId, message.AccountBId, ct);
        if (friendship is null || friendship.DirectGroupId is not null)
            return;

        friendship.SetDirectGroupId(message.GroupId);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
