using OweMe.Modules.Ledger.Core.Entities;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Ledger.Core.Repositories;

internal interface ILedgerRepository
{
    Task<Entry?> GetEntryWithRevisionsAsync(Guid entryId, CancellationToken ct = default);
    Task<Entry?> GetByIdempotencyKeyAsync(Guid groupId, string idempotencyKey, CancellationToken ct = default);
    Task AddEntryAsync(Entry entry, CancellationToken ct = default);
    Task AddRevisionAsync(EntryRevision revision, CancellationToken ct = default);
    Task<PagedResult<EntryRevision>> GetTimelineAsync(Guid groupId, PaginationParams pagination, CancellationToken ct = default);
    Task<IReadOnlyList<EntryRevision>> GetActiveLatestRevisionsAsync(Guid groupId, CancellationToken ct = default);
}
