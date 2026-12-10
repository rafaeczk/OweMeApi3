using OweMe.Modules.Ledger.Core.DTOs;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Ledger.Core.Services;

internal interface ILedgerService
{
    Task<EntryDetailsDto> CreateEntryAsync(AccountId currentAccountId, GroupId groupId, CreateEntryDto dto, CancellationToken ct = default);
    Task<EntryDetailsDto> ReviseEntryAsync(AccountId currentAccountId, EntryId entryId, ReviseEntryDto dto, CancellationToken ct = default);
    Task<EntryDetailsDto> ArchiveEntryAsync(AccountId currentAccountId, EntryId entryId, ArchiveEntryDto dto, CancellationToken ct = default);
    Task<PagedResult<TimelineItemDto>> GetTimelineAsync(AccountId currentAccountId, GroupId groupId, TimelineQueryDto query, CancellationToken ct = default);
    Task<EntryDetailsDto> GetEntryAsync(AccountId currentAccountId, EntryId entryId, CancellationToken ct = default);
    Task<GroupSummaryDto> GetGroupSummaryAsync(AccountId currentAccountId, GroupId groupId, CancellationToken ct = default);
}
