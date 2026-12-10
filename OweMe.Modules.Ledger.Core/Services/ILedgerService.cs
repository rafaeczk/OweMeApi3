using OweMe.Modules.Ledger.Core.DTOs;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Ledger.Core.Services;

internal interface ILedgerService
{
    Task<EntryDetailsDto> CreateEntryAsync(AccountId currentAccountId, Guid groupId, CreateEntryDto dto, CancellationToken ct = default);
    Task<EntryDetailsDto> ReviseEntryAsync(AccountId currentAccountId, Guid entryId, ReviseEntryDto dto, CancellationToken ct = default);
    Task<EntryDetailsDto> ArchiveEntryAsync(AccountId currentAccountId, Guid entryId, ArchiveEntryDto dto, CancellationToken ct = default);
    Task<PagedResult<TimelineItemDto>> GetTimelineAsync(AccountId currentAccountId, Guid groupId, TimelineQueryDto query, CancellationToken ct = default);
    Task<EntryDetailsDto> GetEntryAsync(AccountId currentAccountId, Guid entryId, CancellationToken ct = default);
    Task<GroupSummaryDto> GetGroupSummaryAsync(AccountId currentAccountId, Guid groupId, CancellationToken ct = default);
}
