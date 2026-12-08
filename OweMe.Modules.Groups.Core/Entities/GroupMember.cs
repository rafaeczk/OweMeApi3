using OweMe.Modules.Groups.Core.Exceptions;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Groups.Core.Entities;

internal class GroupMember
{
    public Guid Id { get; private set; }
    public Guid GroupId { get; private set; }
    public Group Group { get; private set; } = null!;
    public AccountId? AccountId { get; private set; }
    public Account? Account { get; private set; }
    public string? GhostName { get; private set; }
    public AccountId AddedBy { get; private set; } = null!;
    public Account AddedByAccount { get; private set; } = null!;
    public DateTime AddedAt { get; private set; }

    public bool IsGhost => AccountId is null;

    private GroupMember() { }

    public static GroupMember CreateUser(Guid groupId, AccountId accountId, AccountId addedBy, DateTime addedAt)
    {
        return new GroupMember
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            AccountId = accountId,
            GhostName = null,
            AddedBy = addedBy,
            AddedAt = addedAt
        };
    }

    public static GroupMember CreateGhost(Guid groupId, string ghostName, AccountId addedBy, DateTime addedAt)
    {
        if (string.IsNullOrWhiteSpace(ghostName))
            throw new InvalidGhostNameException();

        return new GroupMember
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            AccountId = null,
            GhostName = ghostName.Trim(),
            AddedBy = addedBy,
            AddedAt = addedAt
        };
    }
}
