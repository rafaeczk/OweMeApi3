using OweMe.Modules.Currency.Contracts;
using OweMe.Modules.Currency.Contracts.Exceptions;
using OweMe.Modules.Groups.Contracts;
using OweMe.Modules.Ledger.Core.DTOs;
using OweMe.Modules.Ledger.Core.Entities;
using OweMe.Modules.Ledger.Core.Exceptions;
using OweMe.Modules.Ledger.Core.Repositories;
using OweMe.Shared.Abstractions.Errors;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;
using OweMe.Shared.Abstractions.Time;

namespace OweMe.Modules.Ledger.Core.Services;

internal class LedgerService(
    ILedgerRepository ledgerRepository,
    ILedgerUnitOfWork unitOfWork,
    IGroupsModuleApi groupsModuleApi,
    ICurrencyModuleApi currencyModuleApi,
    IClock clock) : ILedgerService
{
    private readonly ILedgerRepository ledgerRepository = ledgerRepository;
    private readonly ILedgerUnitOfWork unitOfWork = unitOfWork;
    private readonly IGroupsModuleApi groupsModuleApi = groupsModuleApi;
    private readonly ICurrencyModuleApi currencyModuleApi = currencyModuleApi;
    private readonly IClock clock = clock;

    public async Task<EntryDetailsDto> CreateEntryAsync(
        AccountId currentAccountId,
        GroupId groupId,
        CreateEntryDto dto,
        CancellationToken ct = default)
    {
        var group = await GetAuthorizedGroupAsync(currentAccountId, groupId, requireActive: true, ct);

        if (string.IsNullOrWhiteSpace(dto.IdempotencyKey))
            throw new InvalidEntryException("Idempotency key is required.");

        var idempotencyKey = dto.IdempotencyKey.Trim();
        var existing = await ledgerRepository.GetByIdempotencyKeyAsync(groupId, idempotencyKey, ct);
        if (existing is not null)
            return MapEntryDetails(existing);

        var entryType = ParseEntryType(dto.Type);
        var currencyInfo = ValidateAndGetCurrency(dto.Currency);
        var title = NormalizeAndValidateTitle(entryType, dto.Title);
        ValidateMembersAndLines(group, dto.PayerMemberId, entryType, dto.Lines);

        var convertedLines = await ConvertLinesForNewCurrencyAsync(currencyInfo, dto.Lines, ct);

        var entry = Entry.Create(groupId, entryType, idempotencyKey);
        var revision = EntryRevision.Create(
            entry.Id,
            version: 1,
            dto.PayerMemberId,
            title,
            currencyInfo.Code,
            archived: false,
            currentAccountId,
            clock.UtcNow(),
            convertedLines);

        entry.Revisions.Add(revision);

        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);
        await ledgerRepository.AddEntryAsync(entry, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return MapEntryDetails(entry);
    }

    public async Task<EntryDetailsDto> ReviseEntryAsync(
        AccountId currentAccountId,
        EntryId entryId,
        ReviseEntryDto dto,
        CancellationToken ct = default)
    {
        var entry = await ledgerRepository.GetEntryWithRevisionsAsync(entryId, ct)
            ?? throw new EntryNotFoundException();

        var group = await GetAuthorizedGroupAsync(currentAccountId, entry.GroupId, requireActive: true, ct);
        var latest = entry.GetLatestRevision() ?? throw new EntryNotFoundException();

        if (latest.Archived)
            throw new EntryAlreadyArchivedException();

        if (dto.ExpectedVersion != latest.Version)
            throw new ConcurrencyException();

        var currencyInfo = ValidateAndGetCurrency(dto.Currency);
        var title = NormalizeAndValidateTitle(entry.Type, dto.Title);
        ValidateMembersAndLines(group, dto.PayerMemberId, entry.Type, dto.Lines);

        var convertedLines = string.Equals(currencyInfo.Code, latest.Currency, StringComparison.OrdinalIgnoreCase)
            ? ConvertLinesForSameCurrency(latest, dto.Lines)
            : await ConvertLinesForNewCurrencyAsync(currencyInfo, dto.Lines, ct);

        var nextRevision = EntryRevision.Create(
            entry.Id,
            latest.Version + 1,
            dto.PayerMemberId,
            title,
            currencyInfo.Code,
            archived: false,
            currentAccountId,
            clock.UtcNow(),
            convertedLines);

        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);
        await ledgerRepository.AddRevisionAsync(nextRevision, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        entry.Revisions.Add(nextRevision);
        return MapEntryDetails(entry);
    }

    public async Task<EntryDetailsDto> ArchiveEntryAsync(
        AccountId currentAccountId,
        EntryId entryId,
        ArchiveEntryDto dto,
        CancellationToken ct = default)
    {
        var entry = await ledgerRepository.GetEntryWithRevisionsAsync(entryId, ct)
            ?? throw new EntryNotFoundException();

        await GetAuthorizedGroupAsync(currentAccountId, entry.GroupId, requireActive: true, ct);
        var latest = entry.GetLatestRevision() ?? throw new EntryNotFoundException();

        if (latest.Archived)
            throw new EntryAlreadyArchivedException();

        if (dto.ExpectedVersion != latest.Version)
            throw new ConcurrencyException();

        var copiedLines = latest.Lines
            .Select(l => (l.MemberId, l.OriginalAmount, l.AmountPln))
            .ToList();

        var archiveRevision = EntryRevision.Create(
            entry.Id,
            latest.Version + 1,
            latest.PayerMemberId,
            latest.Title,
            latest.Currency,
            archived: true,
            currentAccountId,
            clock.UtcNow(),
            copiedLines);

        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);
        await ledgerRepository.AddRevisionAsync(archiveRevision, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        entry.Revisions.Add(archiveRevision);
        return MapEntryDetails(entry);
    }

    public async Task<PagedResult<TimelineItemDto>> GetTimelineAsync(
        AccountId currentAccountId,
        GroupId groupId,
        TimelineQueryDto query,
        CancellationToken ct = default)
    {
        await GetAuthorizedGroupAsync(currentAccountId, groupId, requireActive: false, ct);

        var pageNumber = Math.Max(query.PageNumber ?? 1, 1);
        var pageSize = Math.Clamp(query.PageSize ?? 20, 1, 100);
        var pagination = new PaginationParams(pageNumber, pageSize);

        var page = await ledgerRepository.GetTimelineAsync(groupId, pagination, ct);

        return new PagedResult<TimelineItemDto>
        {
            Items = page.Items.Select(MapTimelineItem).ToList(),
            CurrentPage = page.CurrentPage,
            TotalPages = page.TotalPages
        };
    }

    public async Task<EntryDetailsDto> GetEntryAsync(
        AccountId currentAccountId,
        EntryId entryId,
        CancellationToken ct = default)
    {
        var entry = await ledgerRepository.GetEntryWithRevisionsAsync(entryId, ct)
            ?? throw new EntryNotFoundException();

        await GetAuthorizedGroupAsync(currentAccountId, entry.GroupId, requireActive: false, ct);
        return MapEntryDetails(entry);
    }

    public async Task<GroupSummaryDto> GetGroupSummaryAsync(
        AccountId currentAccountId,
        GroupId groupId,
        CancellationToken ct = default)
    {
        var group = await GetAuthorizedGroupAsync(currentAccountId, groupId, requireActive: false, ct);
        var myMemberId = group.Members.Single(m => m.AccountId == currentAccountId.Value).MemberId;

        var activeRevisions = await ledgerRepository.GetActiveLatestRevisionsAsync(groupId, ct);

        var netBalances = new Dictionary<Guid, long>();
        foreach (var revision in activeRevisions)
        {
            foreach (var line in revision.Lines)
            {
                netBalances[revision.PayerMemberId] =
                    netBalances.GetValueOrDefault(revision.PayerMemberId) + line.AmountPln;
                netBalances[line.MemberId] =
                    netBalances.GetValueOrDefault(line.MemberId) - line.AmountPln;
            }
        }

        var myBalance = netBalances.GetValueOrDefault(myMemberId, 0L);
        var simplifiedForMe = SimplifyDebtsForMember(netBalances, myMemberId);

        var membersById = group.Members.ToDictionary(m => m.MemberId);
        var memberBalances = simplifiedForMe
            .OrderByDescending(x => Math.Abs(x.BalancePln))
            .ThenBy(x => x.OtherMemberId)
            .Select(x =>
            {
                membersById.TryGetValue(x.OtherMemberId, out var member);
                return new MemberBalanceDto(
                    x.OtherMemberId,
                    member?.AccountId,
                    member?.DisplayName ?? member?.GhostName,
                    x.BalancePln);
            })
            .ToList();

        return new GroupSummaryDto(groupId, myBalance, memberBalances);
    }

    private static List<(Guid OtherMemberId, long BalancePln)> SimplifyDebtsForMember(
        Dictionary<Guid, long> netBalances,
        Guid myMemberId)
    {
        var creditors = new PriorityQueue<(Guid MemberId, long Amount), (long NegAmount, Guid MemberId)>();
        var debtors = new PriorityQueue<(Guid MemberId, long Amount), (long NegAmount, Guid MemberId)>();

        foreach (var (memberId, balance) in netBalances)
        {
            if (balance > 0)
                creditors.Enqueue((memberId, balance), (-balance, memberId));
            else if (balance < 0)
                debtors.Enqueue((memberId, -balance), (balance, memberId));
        }

        var result = new List<(Guid OtherMemberId, long BalancePln)>();

        while (creditors.Count > 0 && debtors.Count > 0)
        {
            var creditor = creditors.Dequeue();
            var debtor = debtors.Dequeue();

            var transfer = Math.Min(creditor.Amount, debtor.Amount);

            if (creditor.MemberId == myMemberId)
                result.Add((debtor.MemberId, transfer));
            else if (debtor.MemberId == myMemberId)
                result.Add((creditor.MemberId, -transfer));

            var remainingCredit = creditor.Amount - transfer;
            if (remainingCredit > 0)
                creditors.Enqueue((creditor.MemberId, remainingCredit), (-remainingCredit, creditor.MemberId));

            var remainingDebt = debtor.Amount - transfer;
            if (remainingDebt > 0)
                debtors.Enqueue((debtor.MemberId, remainingDebt), (-remainingDebt, debtor.MemberId));
        }

        return result;
    }

    private async Task<GroupInfoDto> GetAuthorizedGroupAsync(
        AccountId currentAccountId,
        GroupId groupId,
        bool requireActive,
        CancellationToken ct)
    {
        var group = await groupsModuleApi.GetGroupInfoAsync(groupId, ct)
            ?? throw new GroupNotFoundException();

        if (!group.Members.Any(m => m.AccountId == currentAccountId.Value))
            throw new NotGroupMemberException();

        if (requireActive && group.IsArchived)
            throw new GroupArchivedException();

        return group;
    }

    private static EntryType ParseEntryType(string type)
    {
        try
        {
            return new EntryType(type);
        }
        catch (ArgumentException)
        {
            throw new InvalidEntryException("Entry type must be EXPENSE or SETTLEMENT.");
        }
    }

    private CurrencyDto ValidateAndGetCurrency(string currency)
    {
        if (string.IsNullOrWhiteSpace(currency))
            throw new InvalidEntryException("Currency is required.");

        var normalized = currency.Trim().ToUpperInvariant();
        return currencyModuleApi.GetCurrency(normalized)
            ?? throw new InvalidEntryException($"Unsupported currency '{normalized}'.");
    }

    private static string NormalizeAndValidateTitle(EntryType entryType, string? title)
    {
        if (entryType.Value == EntryType.Settlement)
            return string.IsNullOrWhiteSpace(title) ? "Spłata" : title.Trim();

        if (string.IsNullOrWhiteSpace(title))
            throw new InvalidEntryException("Title is required for EXPENSE.");

        return title.Trim();
    }

    private static void ValidateMembersAndLines(
        GroupInfoDto group,
        Guid payerMemberId,
        EntryType entryType,
        IReadOnlyList<EntryLineInputDto>? lines)
    {
        if (lines is null || lines.Count == 0)
            throw new InvalidEntryException("At least one entry line is required.");

        if (entryType.Value == EntryType.Settlement && lines.Count != 1)
            throw new InvalidEntryException("SETTLEMENT must have exactly one line.");

        var memberIds = group.Members.Select(m => m.MemberId).ToHashSet();
        if (!memberIds.Contains(payerMemberId))
            throw new InvalidEntryException("Payer must belong to the entry group.");

        var seenMembers = new HashSet<Guid>();
        foreach (var line in lines)
        {
            if (line.OriginalAmount <= 0)
                throw new InvalidEntryException("Line amount must be greater than zero.");

            if (line.MemberId == payerMemberId)
                throw new InvalidEntryException("Payer cannot appear in entry lines.");

            if (!memberIds.Contains(line.MemberId))
                throw new InvalidEntryException("All line members must belong to the entry group.");

            if (!seenMembers.Add(line.MemberId))
                throw new InvalidEntryException("A member can appear at most once per entry.");
        }
    }

    private async Task<List<(GroupMemberId MemberId, long OriginalAmount, long AmountPln)>> ConvertLinesForNewCurrencyAsync(
        CurrencyDto currencyInfo,
        IReadOnlyList<EntryLineInputDto> lines,
        CancellationToken ct)
    {
        if (currencyInfo.Code == "PLN")
        {
            return lines
                .Select(l => ((GroupMemberId)l.MemberId, l.OriginalAmount, l.OriginalAmount))
                .ToList();
        }

        var rate = await currencyModuleApi.GetRateToPlnAsync(currencyInfo.Code, ct);
        if (rate <= 0m)
            throw new ExchangeRateUnavailableException(currencyInfo.Code, "Exchange rate must be positive.");

        var scale = Pow10(currencyInfo.Decimals);

        var result = new List<(GroupMemberId, long, long)>(lines.Count);
        foreach (var line in lines)
        {
            var amountPlnDecimal = line.OriginalAmount * rate * 100m / scale;
            var amountPln = (long)Math.Round(amountPlnDecimal, 0, MidpointRounding.AwayFromZero);
            if (amountPln <= 0)
                throw new InvalidEntryException("Converted PLN amount must be greater than zero.");

            result.Add((line.MemberId, line.OriginalAmount, amountPln));
        }

        return result;
    }

    private static List<(GroupMemberId MemberId, long OriginalAmount, long AmountPln)> ConvertLinesForSameCurrency(
        EntryRevision previousRevision,
        IReadOnlyList<EntryLineInputDto> lines)
    {
        var previousByMember = previousRevision.Lines.ToDictionary(l => l.MemberId);
        var totalPrevPln = previousRevision.Lines.Sum(l => l.AmountPln);
        var totalPrevOriginal = previousRevision.Lines.Sum(l => l.OriginalAmount);

        var result = new List<(GroupMemberId, long, long)>(lines.Count);
        foreach (var line in lines)
        {
            long amountPln;
            if (previousByMember.TryGetValue(line.MemberId, out var prevLine))
            {
                if (prevLine.OriginalAmount == line.OriginalAmount)
                {
                    amountPln = prevLine.AmountPln;
                }
                else
                {
                    var scaled = (decimal)line.OriginalAmount * prevLine.AmountPln / prevLine.OriginalAmount;
                    amountPln = (long)Math.Round(scaled, 0, MidpointRounding.AwayFromZero);
                }
            }
            else
            {
                var scaled = (decimal)line.OriginalAmount * totalPrevPln / totalPrevOriginal;
                amountPln = (long)Math.Round(scaled, 0, MidpointRounding.AwayFromZero);
            }

            if (amountPln <= 0)
                throw new InvalidEntryException("Converted PLN amount must be greater than zero.");

            result.Add((line.MemberId, line.OriginalAmount, amountPln));
        }

        return result;
    }

    private static decimal Pow10(int exponent)
    {
        decimal result = 1m;
        for (var i = 0; i < exponent; i++)
            result *= 10m;
        return result;
    }

    private static EntryDetailsDto MapEntryDetails(Entry entry)
    {
        var orderedRevisions = entry.Revisions
            .OrderByDescending(r => r.Version)
            .Select(MapRevision)
            .ToList();

        return new EntryDetailsDto(
            entry.Id,
            entry.GroupId,
            entry.Type.Value,
            entry.IdempotencyKey,
            orderedRevisions[0],
            orderedRevisions);
    }

    private static EntryRevisionDto MapRevision(EntryRevision revision)
        => new(
            revision.Id,
            revision.EntryId,
            revision.Version,
            revision.PayerMemberId,
            revision.Title,
            revision.Currency,
            revision.Archived,
            revision.AuthorAccountId.Value,
            revision.CreatedAt,
            revision.Lines.Select(l => new EntryLineDto(l.MemberId, l.OriginalAmount, l.AmountPln)).ToList());

    private static TimelineItemDto MapTimelineItem(EntryRevision revision)
        => new(
            revision.EntryId,
            revision.Entry.Type.Value,
            revision.Id,
            revision.Version,
            revision.PayerMemberId,
            revision.Title,
            revision.Currency,
            revision.Archived,
            revision.AuthorAccountId.Value,
            revision.CreatedAt,
            revision.Lines.Select(l => new EntryLineDto(l.MemberId, l.OriginalAmount, l.AmountPln)).ToList());
}
