using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Friends.Core.Entities;

internal class FriendInviteToken
{
    public FriendInviteTokenId Id { get; private set; } = null!;
    public string TokenHash { get; private set; } = null!;
    public AccountId IssuerAccountId { get; private set; } = null!;
    public Account IssuerAccount { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? UsedAt { get; private set; }

    private FriendInviteToken() { }

    public static FriendInviteToken Create(AccountId issuerAccountId, string tokenHash, DateTime createdAt, DateTime expiresAt)
    {
        return new FriendInviteToken
        {
            Id = Guid.NewGuid(),
            TokenHash = tokenHash,
            IssuerAccountId = issuerAccountId,
            CreatedAt = createdAt,
            ExpiresAt = expiresAt,
            UsedAt = null
        };
    }
}
