using OweMe.Modules.Ledger.Core.Entities;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Ledger.Core.Repositories;

internal interface ILedgerRepository
{
    Task<Entry?> GetEntryWithRevisionsAsync(EntryId entryId, CancellationToken ct = default);
    Task<Entry?> GetByIdempotencyKeyAsync(GroupId groupId, string idempotencyKey, CancellationToken ct = default);
    Task AddEntryAsync(Entry entry, CancellationToken ct = default);
    Task AddRevisionAsync(EntryRevision revision, CancellationToken ct = default);
    Task<PagedResult<EntryRevision>> GetTimelineAsync(GroupId groupId, PaginationParams pagination, CancellationToken ct = default);
    Task<IReadOnlyList<EntryRevision>> GetActiveLatestRevisionsAsync(GroupId groupId, CancellationToken ct = default);
}
