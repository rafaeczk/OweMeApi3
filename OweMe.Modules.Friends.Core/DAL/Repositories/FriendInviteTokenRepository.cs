using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Friends.Core.Entities;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Friends.Core.DAL.Repositories;

internal class FriendInviteTokenRepository(FriendsDbContext context) : IFriendInviteTokenRepository
{
    private readonly FriendsDbContext context = context;

    public Task InvalidateActiveTokensAsync(AccountId issuerAccountId, DateTime now, CancellationToken ct = default)
        => context.FriendInviteTokens
            .Where(t => t.IssuerAccountId == issuerAccountId && t.UsedAt == null && t.ExpiresAt > now)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.ExpiresAt, now), ct);

    public async Task CreateAsync(FriendInviteToken token, CancellationToken ct = default)
        => await context.FriendInviteTokens.AddAsync(token, ct);

    public async Task<AccountId?> TryConsumeTokenAsync(string tokenHash, DateTime now, TimeSpan gracePeriod, CancellationToken ct = default)
    {
        var minExpiresAt = now - gracePeriod;

        var updatedRows = await context.FriendInviteTokens
            .Where(t => t.TokenHash == tokenHash && t.UsedAt == null && t.ExpiresAt > minExpiresAt)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, now), ct);

        if (updatedRows == 0)
            return null;

        return await context.FriendInviteTokens
            .Where(t => t.TokenHash == tokenHash)
            .Select(t => t.IssuerAccountId)
            .SingleOrDefaultAsync(ct);
    }
}
