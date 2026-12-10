using OweMe.Modules.Groups.Core.Exceptions;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Groups.Core.Entities;

internal class Group
{
    public GroupId Id { get; private set; } = null!;
    public GroupType Type { get; private set; } = null!;
    public string? Name { get; private set; }
    public string? DirectPairKey { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    public ICollection<GroupMember> Members { get; private set; } = new List<GroupMember>();

    private Group() { }

    public static Group CreateGroup(string name, AccountId creatorId, DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidGroupNameException();

        GroupId groupId = Guid.NewGuid();
        var group = new Group
        {
            Id = groupId,
            Type = new GroupType(GroupType.Group),
            Name = name.Trim(),
            CreatedAt = createdAt,
            ArchivedAt = null
        };

        group.Members.Add(GroupMember.CreateUser(groupId, creatorId, creatorId, createdAt));
        return group;
    }

    public static string CreateDirectPairKey(AccountId first, AccountId second)
    {
        var (a, b) = first.Value.CompareTo(second.Value) < 0
            ? (first.Value, second.Value)
            : (second.Value, first.Value);

        return $"{a:D}:{b:D}";
    }

    public static Group CreateDirectWithUser(AccountId accountAId, AccountId accountBId, DateTime createdAt)
    {
        if (accountAId == accountBId)
            throw new CannotCreateDirectGroupWithSelfException();

        GroupId groupId = Guid.NewGuid();
        var group = new Group
        {
            Id = groupId,
            Type = new GroupType(GroupType.Direct),
            Name = null,
            DirectPairKey = CreateDirectPairKey(accountAId, accountBId),
            CreatedAt = createdAt,
            ArchivedAt = null
        };

        group.Members.Add(GroupMember.CreateUser(groupId, accountAId, accountAId, createdAt));
        group.Members.Add(GroupMember.CreateUser(groupId, accountBId, accountAId, createdAt));
        return group;
    }

    public static Group CreateDirectWithGhost(AccountId creatorId, string ghostName, DateTime createdAt)
    {
        GroupId groupId = Guid.NewGuid();
        var group = new Group
        {
            Id = groupId,
            Type = new GroupType(GroupType.Direct),
            Name = null,
            CreatedAt = createdAt,
            ArchivedAt = null
        };

        group.Members.Add(GroupMember.CreateUser(groupId, creatorId, creatorId, createdAt));
        group.Members.Add(GroupMember.CreateGhost(groupId, ghostName, creatorId, createdAt));
        return group;
    }

    public GroupMember AddUserMember(AccountId accountId, AccountId addedBy, DateTime addedAt)
    {
        EnsureModifiableGroup();

        if (Members.Any(m => m.AccountId is not null && m.AccountId == accountId))
            throw new MemberAlreadyInGroupException();

        var member = GroupMember.CreateUser(Id, accountId, addedBy, addedAt);
        Members.Add(member);
        return member;
    }

    public GroupMember AddGhostMember(string ghostName, AccountId addedBy, DateTime addedAt)
    {
        EnsureModifiableGroup();

        if (string.IsNullOrWhiteSpace(ghostName))
            throw new InvalidGhostNameException();

        var normalized = ghostName.Trim();
        if (Members.Any(m => m.IsGhost && string.Equals(m.GhostName, normalized, StringComparison.OrdinalIgnoreCase)))
            throw new GhostAlreadyInGroupException();

        var member = GroupMember.CreateGhost(Id, normalized, addedBy, addedAt);
        Members.Add(member);
        return member;
    }

    public void RemoveMember(GroupMemberId memberId)
    {
        EnsureModifiableGroup();

        var member = Members.SingleOrDefault(m => m.Id == memberId)
            ?? throw new GroupMemberNotFoundException();

        Members.Remove(member);
    }

    public void Rename(string name)
    {
        EnsureModifiableGroup();

        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidGroupNameException();

        Name = name.Trim();
    }

    public void Archive(DateTime archivedAt)
    {
        if (Type.Value == GroupType.Direct)
            throw new CannotArchiveDirectGroupException();

        if (ArchivedAt is not null)
            throw new GroupArchivedException();

        ArchivedAt = archivedAt;
    }

    public bool IsMember(AccountId accountId) => Members.Any(m => m.AccountId is not null && m.AccountId == accountId);

    private void EnsureModifiableGroup()
    {
        if (Type.Value == GroupType.Direct)
            throw new CannotModifyDirectGroupException();

        if (ArchivedAt is not null)
            throw new GroupArchivedException();
    }
}
