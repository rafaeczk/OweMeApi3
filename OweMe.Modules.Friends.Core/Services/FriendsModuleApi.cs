using OweMe.Modules.Friends.Contracts;
using OweMe.Modules.Friends.Core.Repositories;

namespace OweMe.Modules.Friends.Core.Services;

internal class FriendsModuleApi(IFriendshipRepository friendshipRepository) : IFriendsModuleApi
{
    private readonly IFriendshipRepository friendshipRepository = friendshipRepository;

    public Task<bool> AreFriendsAsync(Guid accountAId, Guid accountBId, CancellationToken ct = default)
        => friendshipRepository.ExistsAsync(accountAId, accountBId, ct);
}
