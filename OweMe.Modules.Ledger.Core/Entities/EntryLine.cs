namespace OweMe.Modules.Ledger.Core.Entities;

internal class EntryLine
{
    public Guid RevisionId { get; private set; }
    public EntryRevision Revision { get; private set; } = null!;
    public Guid MemberId { get; private set; }
    public long OriginalAmount { get; private set; }
    public long AmountPln { get; private set; }

    private EntryLine() { }

    public static EntryLine Create(Guid revisionId, Guid memberId, long originalAmount, long amountPln)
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
