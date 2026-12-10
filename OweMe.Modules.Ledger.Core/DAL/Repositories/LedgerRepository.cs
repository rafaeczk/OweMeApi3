using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Ledger.Core.Entities;
using OweMe.Modules.Ledger.Core.Repositories;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Ledger.Core.DAL.Repositories;

internal class LedgerRepository(LedgerDbContext context) : ILedgerRepository
{
    private readonly LedgerDbContext context = context;

    public Task<Entry?> GetEntryWithRevisionsAsync(EntryId entryId, CancellationToken ct = default)
        => context.Entries
            .AsNoTracking()
            .Include(e => e.Revisions)
                .ThenInclude(r => r.Lines)
            .SingleOrDefaultAsync(e => e.Id == entryId, ct);

    public Task<Entry?> GetByIdempotencyKeyAsync(GroupId groupId, string idempotencyKey, CancellationToken ct = default)
        => context.Entries
            .AsNoTracking()
            .Include(e => e.Revisions)
                .ThenInclude(r => r.Lines)
            .SingleOrDefaultAsync(e => e.GroupId == groupId && e.IdempotencyKey == idempotencyKey, ct);

    public async Task AddEntryAsync(Entry entry, CancellationToken ct = default)
        => await context.Entries.AddAsync(entry, ct);

    public async Task AddRevisionAsync(EntryRevision revision, CancellationToken ct = default)
        => await context.EntryRevisions.AddAsync(revision, ct);

    public async Task<PagedResult<EntryRevision>> GetTimelineAsync(
        GroupId groupId,
        PaginationParams pagination,
        CancellationToken ct = default)
    {
        var query = context.EntryRevisions
            .AsNoTracking()
            .Include(r => r.Entry)
            .Include(r => r.Lines)
            .Where(r => r.Entry.GroupId == groupId);

        var totalItems = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Version)
            .Skip((pagination.PageNumber - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .ToListAsync(ct);

        return new PagedResult<EntryRevision>(items, totalItems, pagination);
    }

    public async Task<IReadOnlyList<EntryRevision>> GetActiveLatestRevisionsAsync(
        GroupId groupId,
        CancellationToken ct = default)
        => await context.EntryRevisions
            .AsNoTracking()
            .Include(r => r.Lines)
            .Where(r => r.Entry.GroupId == groupId
                && !r.Archived
                && r.Version == context.EntryRevisions
                    .Where(r2 => r2.EntryId == r.EntryId)
                    .Max(r2 => r2.Version))
            .ToListAsync(ct);
}
