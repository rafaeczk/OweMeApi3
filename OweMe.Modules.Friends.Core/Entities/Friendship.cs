using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Friends.Core.Entities;

internal class Friendship
{
    public AccountId AccountAId { get; private set; } = null!;
    public AccountId AccountBId { get; private set; } = null!;
    public Account AccountA { get; private set; } = null!;
    public Account AccountB { get; private set; } = null!;
    public GroupId? DirectGroupId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Friendship() { }

    public static (AccountId First, AccountId Second) NormalizePair(AccountId first, AccountId second)
        => first.Value.CompareTo(second.Value) < 0 ? (first, second) : (second, first);

    public static Friendship Create(AccountId firstAccountId, AccountId secondAccountId, DateTime createdAt)
    {
        var (a, b) = NormalizePair(firstAccountId, secondAccountId);

        return new Friendship
        {
            AccountAId = a,
            AccountBId = b,
            CreatedAt = createdAt
        };
    }

    public Account GetFriendAccount(AccountId currentAccountId)
        => AccountAId == currentAccountId ? AccountB : AccountA;

    public void SetDirectGroupId(GroupId directGroupId)
        => DirectGroupId = directGroupId;
}
