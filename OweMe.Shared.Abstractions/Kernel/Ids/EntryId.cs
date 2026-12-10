using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Shared.Abstractions.Kernel.Ids;

public class EntryId(Guid value) : TypeId(value)
{
    public static implicit operator EntryId(Guid id) => new(id);
    public static implicit operator Guid(EntryId id) => id.Value;
}
