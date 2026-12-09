using OweMe.Modules.Friends.Core.Entities;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Friends.Core.Repositories;

internal interface IFriendInviteTokenRepository
{
    Task InvalidateActiveTokensAsync(AccountId issuerAccountId, DateTime now, CancellationToken ct = default);
    Task CreateAsync(FriendInviteToken token, CancellationToken ct = default);
    Task<AccountId?> TryConsumeTokenAsync(string tokenHash, DateTime now, TimeSpan gracePeriod, CancellationToken ct = default);
}
