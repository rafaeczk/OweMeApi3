using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Ledger.Core.Entities;

internal class EntryLine
{
    public EntryRevisionId RevisionId { get; private set; } = null!;
    public EntryRevision Revision { get; private set; } = null!;
    public GroupMemberId MemberId { get; private set; } = null!;
    public long OriginalAmount { get; private set; }
    public long AmountPln { get; private set; }

    private EntryLine() { }

    public static EntryLine Create(EntryRevisionId revisionId, GroupMemberId memberId, long originalAmount, long amountPln)
    {
        return new EntryLine
        {
            RevisionId = revisionId,
            MemberId = memberId,
            OriginalAmount = originalAmount,
            AmountPln = amountPln
        };
    }
}
