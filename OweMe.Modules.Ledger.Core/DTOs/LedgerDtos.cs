namespace OweMe.Modules.Ledger.Core.DTOs;

public record EntryLineInputDto(Guid MemberId, long OriginalAmount);

public record CreateEntryDto(
    string Type,
    string IdempotencyKey,
    Guid PayerMemberId,
    string? Title,
    string Currency,
    IReadOnlyList<EntryLineInputDto> Lines);

public record ReviseEntryDto(
    int ExpectedVersion,
    Guid PayerMemberId,
    string? Title,
    string Currency,
    IReadOnlyList<EntryLineInputDto> Lines);

public record ArchiveEntryDto(int ExpectedVersion);

public record TimelineQueryDto(int? PageNumber = 1, int? PageSize = 20);

public record EntryLineDto(Guid MemberId, long OriginalAmount, long AmountPln);

public record EntryRevisionDto(
    Guid Id,
    Guid EntryId,
    int Version,
    Guid PayerMemberId,
    string Title,
    string Currency,
    bool Archived,
    Guid AuthorAccountId,
    DateTime CreatedAt,
    IReadOnlyList<EntryLineDto> Lines);

public record EntryDetailsDto(
    Guid Id,
    Guid GroupId,
    string Type,
    string IdempotencyKey,
    EntryRevisionDto Current,
    IReadOnlyList<EntryRevisionDto> History);

public record TimelineItemDto(
    Guid EntryId,
    string Type,
    Guid RevisionId,
    int Version,
    Guid PayerMemberId,
    string Title,
    string Currency,
    bool Archived,
    Guid AuthorAccountId,
    DateTime CreatedAt,
    IReadOnlyList<EntryLineDto> Lines);

public record MemberBalanceDto(
    Guid MemberId,
    Guid? AccountId,
    string? DisplayName,
    long BalancePln);

public record GroupSummaryDto(
    Guid GroupId,
    long MyBalancePln,
    IReadOnlyList<MemberBalanceDto> MemberBalances);
