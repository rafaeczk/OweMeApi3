using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Shared.Abstractions.Kernel.Ids;

public class GroupId(Guid value) : TypeId(value)
{
    public static implicit operator GroupId(Guid id) => new(id);
    public static implicit operator Guid(GroupId id) => id.Value;
}
