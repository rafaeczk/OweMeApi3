using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Ledger.Core.Entities;

internal class EntryRevision
{
    public EntryRevisionId Id { get; private set; } = null!;
    public EntryId EntryId { get; private set; } = null!;
    public Entry Entry { get; private set; } = null!;
    public int Version { get; private set; }
    public GroupMemberId PayerMemberId { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public string Currency { get; private set; } = null!;
    public bool Archived { get; private set; }
    public AccountId AuthorAccountId { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    public ICollection<EntryLine> Lines { get; private set; } = new List<EntryLine>();

    private EntryRevision() { }

    public static EntryRevision Create(
        EntryId entryId,
        int version,
        GroupMemberId payerMemberId,
        string title,
        string currency,
        bool archived,
        AccountId authorAccountId,
        DateTime createdAt,
        IEnumerable<(GroupMemberId MemberId, long OriginalAmount, long AmountPln)> lines)
    {
        EntryRevisionId revisionId = Guid.NewGuid();
        var revision = new EntryRevision
        {
            Id = revisionId,
            EntryId = entryId,
            Version = version,
            PayerMemberId = payerMemberId,
            Title = title,
            Currency = currency,
            Archived = archived,
            AuthorAccountId = authorAccountId,
            CreatedAt = createdAt
        };

        foreach (var (memberId, originalAmount, amountPln) in lines)
        {
            revision.Lines.Add(EntryLine.Create(revisionId, memberId, originalAmount, amountPln));
        }

        return revision;
    }
}
