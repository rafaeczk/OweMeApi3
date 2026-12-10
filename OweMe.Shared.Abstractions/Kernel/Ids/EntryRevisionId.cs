using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Shared.Abstractions.Kernel.Ids;

public class EntryRevisionId(Guid value) : TypeId(value)
{
    public static implicit operator EntryRevisionId(Guid id) => new(id);
    public static implicit operator Guid(EntryRevisionId id) => id.Value;
}
