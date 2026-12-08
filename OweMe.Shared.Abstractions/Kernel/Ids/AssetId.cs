using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Shared.Abstractions.Kernel.Ids;

public class AssetId : TypeId
{
    public AssetId(Guid value) : base(value) { }

    private AssetId() : base(Guid.Empty) { }
}
