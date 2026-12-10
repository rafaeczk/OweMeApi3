using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Shared.Abstractions.Kernel.Ids;

public class GroupMemberId(Guid value) : TypeId(value)
{
    public static implicit operator GroupMemberId(Guid id) => new(id);
    public static implicit operator Guid(GroupMemberId id) => id.Value;
}
