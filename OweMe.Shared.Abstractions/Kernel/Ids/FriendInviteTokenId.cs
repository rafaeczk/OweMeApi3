using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Shared.Abstractions.Kernel.Ids;

public class FriendInviteTokenId(Guid value) : TypeId(value)
{
    public static implicit operator FriendInviteTokenId(Guid id) => new(id);
    public static implicit operator Guid(FriendInviteTokenId id) => id.Value;
}
