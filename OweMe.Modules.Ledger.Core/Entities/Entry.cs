using OweMe.Shared.Abstractions.Kernel.Types;

namespace OweMe.Modules.Ledger.Core.Entities;

internal class Entry : AggregateRoot<Guid>
{
    public Guid GroupId { get; private set; }
    public EntryType Type { get; private set; } = null!;
    public string IdempotencyKey { get; private set; } = null!;

    public ICollection<EntryRevision> Revisions { get; private set; } = new List<EntryRevision>();

    private Entry() { }

    public static Entry Create(Guid groupId, EntryType type, string idempotencyKey)
    {
        var entry = new Entry
        {
            Id = Guid.NewGuid(),
            GroupId = groupId,
            Type = type,
            IdempotencyKey = idempotencyKey.Trim()
        };
        entry.IncrementVersion();
        return entry;
    }

    public EntryRevision? GetLatestRevision()
        => Revisions.OrderByDescending(r => r.Version).FirstOrDefault();
}
