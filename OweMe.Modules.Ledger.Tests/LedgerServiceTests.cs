using System.Net;
using Microsoft.Data.Sqlite;
using Xunit;
using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Currency.Contracts;
using OweMe.Modules.Currency.Contracts.Exceptions;
using OweMe.Modules.Groups.Contracts;
using OweMe.Modules.Ledger.Core.DAL;
using OweMe.Modules.Ledger.Core.DAL.Repositories;
using OweMe.Modules.Ledger.Core.DTOs;
using OweMe.Modules.Ledger.Core.Entities;
using OweMe.Modules.Ledger.Core.Exceptions;
using OweMe.Modules.Ledger.Core.Services;
using OweMe.Shared.Abstractions.Errors;
using OweMe.Shared.Abstractions.Time;

namespace OweMe.Modules.Ledger.Tests;

public sealed class LedgerServiceTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly LedgerDbContext dbContext;
    private readonly FakeGroupsModuleApi groupsApi;
    private readonly FakeCurrencyModuleApi rateProvider;
    private readonly FakeClock clock;
    private readonly LedgerService service;

    private readonly Guid groupId = Guid.NewGuid();
    private readonly Guid accountAId = Guid.NewGuid();
    private readonly Guid accountBId = Guid.NewGuid();
    private readonly Guid outsiderAccountId = Guid.NewGuid();
    private readonly Guid memberAId = Guid.NewGuid();
    private readonly Guid memberBId = Guid.NewGuid();
    private readonly Guid ghostMemberId = Guid.NewGuid();

    public LedgerServiceTests()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<LedgerDbContext>()
            .UseSqlite(connection)
            .Options;

        dbContext = new LedgerDbContext(options);
        dbContext.Database.EnsureCreated();

        groupsApi = new FakeGroupsModuleApi();
        groupsApi.AddGroup(new GroupInfoDto(
            groupId,
            IsArchived: false,
            Members:
            [
                new GroupMemberInfoDto(memberAId, accountAId, null, "Alicja"),
                new GroupMemberInfoDto(memberBId, accountBId, null, "Bartek"),
                new GroupMemberInfoDto(ghostMemberId, null, "Janek (duch)", "Janek (duch)")
            ]));

        rateProvider = new FakeCurrencyModuleApi();
        clock = new FakeClock(new DateTime(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc));

        service = new LedgerService(
            new LedgerRepository(dbContext),
            new LedgerUnitOfWork(dbContext),
            groupsApi,
            rateProvider,
            clock);
    }

    public void Dispose()
    {
        dbContext.Dispose();
        connection.Dispose();
    }

    [Fact]
    public async Task Test01_Eur100AtRate430_Produces10000OriginalAnd43000Pln()
    {
        rateProvider.SetRate("EUR", 4.30m);

        var result = await service.CreateEntryAsync(
            accountAId,
            groupId,
            new CreateEntryDto(
                "EXPENSE",
                "idem-1",
                memberAId,
                "Kolacja",
                "EUR",
                [new EntryLineInputDto(memberBId, 10000)]));

        var line = Assert.Single(result.Current.Lines);
        Assert.Equal(10000, line.OriginalAmount);
        Assert.Equal(43000, line.AmountPln);
    }

    [Fact]
    public async Task Test02_ReviseTo10EurAfterRateChange_UsesPreviousLineRatio()
    {
        rateProvider.SetRate("EUR", 4.30m);
        var created = await service.CreateEntryAsync(
            accountAId,
            groupId,
            new CreateEntryDto(
                "EXPENSE",
                "idem-2",
                memberAId,
                "Bilety",
                "EUR",
                [new EntryLineInputDto(memberBId, 10000)]));

        // Rate changes, but revision in same currency must NOT use the new rate
        rateProvider.SetRate("EUR", 5.00m);
        clock.Advance(TimeSpan.FromMinutes(5));

        var revised = await service.ReviseEntryAsync(
            accountAId,
            created.Id,
            new ReviseEntryDto(
                ExpectedVersion: 1,
                memberAId,
                "Bilety po korekcie",
                "EUR",
                [new EntryLineInputDto(memberBId, 1000)]));

        var line = Assert.Single(revised.Current.Lines);
        Assert.Equal(1000, line.OriginalAmount);
        Assert.Equal(4300, line.AmountPln);
        Assert.Equal(1, rateProvider.CallCount);
    }

    [Fact]
    public async Task Test03_Jpy100_HasZeroDecimalsAndConvertsToGroszeWithAwayFromZero()
    {
        // 100 JPY * 0.02755 PLN/JPY * 100 groszy = 275.5 -> 276 groszy
        rateProvider.SetRate("JPY", 0.02755m);

        var result = await service.CreateEntryAsync(
            accountAId,
            groupId,
            new CreateEntryDto(
                "EXPENSE",
                "idem-3",
                memberAId,
                "Ramen",
                "JPY",
                [new EntryLineInputDto(memberBId, 100)]));

        var line = Assert.Single(result.Current.Lines);
        Assert.Equal(100, line.OriginalAmount);
        Assert.Equal(276, line.AmountPln);
    }

    [Fact]
    public async Task Test04_RevisionCreatesVersion2_AndVersion1RemainsUnchanged()
    {
        var created = await service.CreateEntryAsync(
            accountAId,
            groupId,
            new CreateEntryDto(
                "EXPENSE",
                "idem-4",
                memberAId,
                "Zakupy",
                "PLN",
                [new EntryLineInputDto(memberBId, 5000)]));

        clock.Advance(TimeSpan.FromMinutes(10));
        var revised = await service.ReviseEntryAsync(
            accountBId,
            created.Id,
            new ReviseEntryDto(
                ExpectedVersion: 1,
                memberAId,
                "Zakupy - poprawka",
                "PLN",
                [
                    new EntryLineInputDto(memberBId, 3000),
                    new EntryLineInputDto(ghostMemberId, 2000)
                ]));

        Assert.Equal(2, revised.Current.Version);
        Assert.Equal(2, revised.History.Count);

        var v1 = revised.History.Single(r => r.Version == 1);
        Assert.Equal("Zakupy", v1.Title);
        Assert.Equal(accountAId, v1.AuthorAccountId);
        var v1Line = Assert.Single(v1.Lines);
        Assert.Equal(memberBId, v1Line.MemberId);
        Assert.Equal(5000, v1Line.OriginalAmount);
        Assert.Equal(5000, v1Line.AmountPln);

        var v2 = revised.History.Single(r => r.Version == 2);
        Assert.Equal("Zakupy - poprawka", v2.Title);
        Assert.Equal(accountBId, v2.AuthorAccountId);
        Assert.Equal(2, v2.Lines.Count);
    }

    [Fact]
    public async Task Test05_TwoRevisionsWithSameExpectedVersion_SecondGets409Conflict()
    {
        var created = await service.CreateEntryAsync(
            accountAId,
            groupId,
            new CreateEntryDto(
                "EXPENSE",
                "idem-5",
                memberAId,
                "Pizza",
                "PLN",
                [new EntryLineInputDto(memberBId, 4000)]));

        await service.ReviseEntryAsync(
            accountAId,
            created.Id,
            new ReviseEntryDto(1, memberAId, "Pizza v2", "PLN", [new EntryLineInputDto(memberBId, 4500)]));

        var ex = await Assert.ThrowsAsync<ConcurrencyException>(() =>
            service.ReviseEntryAsync(
                accountBId,
                created.Id,
                new ReviseEntryDto(1, memberAId, "Pizza v2 conflict", "PLN", [new EntryLineInputDto(memberBId, 5000)])));

        Assert.Equal(HttpStatusCode.Conflict, ex.StatusCode);

        // Also verify DB UNIQUE(EntryId, Version) violation maps to ConcurrencyException (409)
        var duplicateRev = EntryRevision.Create(
            created.Id,
            version: 2,
            memberAId,
            "Direct duplicate",
            "PLN",
            archived: false,
            accountAId,
            clock.UtcNow(),
            [(memberBId, 1000, 1000)]);

        dbContext.EntryRevisions.Add(duplicateRev);
        var uow = new LedgerUnitOfWork(dbContext);
        var dbConflict = await Assert.ThrowsAsync<ConcurrencyException>(() => uow.SaveChangesAsync());
        Assert.Equal(HttpStatusCode.Conflict, dbConflict.StatusCode);
    }

    [Fact]
    public async Task Test06_RepeatedIdempotencyKey_DoesNotCreateDuplicate()
    {
        var dto = new CreateEntryDto(
            "EXPENSE",
            "same-key",
            memberAId,
            "Kawa",
            "PLN",
            [new EntryLineInputDto(memberBId, 1500)]);

        var first = await service.CreateEntryAsync(accountAId, groupId, dto);
        var second = await service.CreateEntryAsync(accountAId, groupId, dto);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(1, await dbContext.Entries.CountAsync());
        Assert.Equal(1, await dbContext.EntryRevisions.CountAsync());
    }

    [Fact]
    public async Task Test07_OutsiderCannotReadOrWrite()
    {
        var created = await service.CreateEntryAsync(
            accountAId,
            groupId,
            new CreateEntryDto(
                "EXPENSE",
                "idem-7",
                memberAId,
                "Tajne",
                "PLN",
                [new EntryLineInputDto(memberBId, 1000)]));

        await Assert.ThrowsAsync<NotGroupMemberException>(() =>
            service.CreateEntryAsync(
                outsiderAccountId,
                groupId,
                new CreateEntryDto("EXPENSE", "idem-7b", memberAId, "X", "PLN", [new EntryLineInputDto(memberBId, 100)])));

        await Assert.ThrowsAsync<NotGroupMemberException>(() =>
            service.ReviseEntryAsync(
                outsiderAccountId,
                created.Id,
                new ReviseEntryDto(1, memberAId, "Hack", "PLN", [new EntryLineInputDto(memberBId, 100)])));

        await Assert.ThrowsAsync<NotGroupMemberException>(() =>
            service.ArchiveEntryAsync(outsiderAccountId, created.Id, new ArchiveEntryDto(1)));

        await Assert.ThrowsAsync<NotGroupMemberException>(() =>
            service.GetEntryAsync(outsiderAccountId, created.Id));

        await Assert.ThrowsAsync<NotGroupMemberException>(() =>
            service.GetTimelineAsync(outsiderAccountId, groupId, new TimelineQueryDto()));

        await Assert.ThrowsAsync<NotGroupMemberException>(() =>
            service.GetGroupSummaryAsync(outsiderAccountId, groupId));
    }

    [Fact]
    public async Task Test08_SettlementWithTwoLines_IsRejected()
    {
        var ex = await Assert.ThrowsAsync<InvalidEntryException>(() =>
            service.CreateEntryAsync(
                accountAId,
                groupId,
                new CreateEntryDto(
                    "SETTLEMENT",
                    "idem-8",
                    memberAId,
                    null,
                    "PLN",
                    [
                        new EntryLineInputDto(memberBId, 1000),
                        new EntryLineInputDto(ghostMemberId, 1000)
                    ])));

        Assert.Equal(HttpStatusCode.BadRequest, ex.StatusCode);
        Assert.Equal(0, await dbContext.Entries.CountAsync());
    }

    [Fact]
    public async Task Test09_ErrorDuringLineSave_LeavesNoEntryOrRevision()
    {
        // Trigger a DB-level failure during line persistence (CK_EntryLines_AmountPln_Positive: AmountPln > 0)
        // inside a transaction using the same repository + unit of work pattern
        var uow = new LedgerUnitOfWork(dbContext);
        var repo = new LedgerRepository(dbContext);

        var entry = Entry.Create(groupId, new EntryType(EntryType.Expense), "idem-9");
        var revision = EntryRevision.Create(
            entry.Id,
            1,
            memberAId,
            "Broken",
            "PLN",
            archived: false,
            accountAId,
            clock.UtcNow(),
            [(memberBId, 1000, 0)]); // violates AmountPln > 0 check constraint

        entry.Revisions.Add(revision);

        await Assert.ThrowsAnyAsync<DbUpdateException>(async () =>
        {
            await using var tx = await uow.BeginTransactionAsync();
            await repo.AddEntryAsync(entry);
            await uow.SaveChangesAsync();
            await tx.CommitAsync();
        });

        dbContext.ChangeTracker.Clear();
        Assert.Equal(0, await dbContext.Entries.CountAsync());
        Assert.Equal(0, await dbContext.EntryRevisions.CountAsync());
        Assert.Equal(0, await dbContext.EntryLines.CountAsync());
    }

    [Fact]
    public async Task Test10_ExpenseIn1v1GroupWithGhost_Succeeds()
    {
        var directGhostGroupId = Guid.NewGuid();
        var userMemberId = Guid.NewGuid();
        var directGhostId = Guid.NewGuid();

        groupsApi.AddGroup(new GroupInfoDto(
            directGhostGroupId,
            IsArchived: false,
            Members:
            [
                new GroupMemberInfoDto(userMemberId, accountAId, null),
                new GroupMemberInfoDto(directGhostId, null, "Duch Marek")
            ]));

        var created = await service.CreateEntryAsync(
            accountAId,
            directGhostGroupId,
            new CreateEntryDto(
                "EXPENSE",
                "idem-10",
                userMemberId,
                "Obiad z duchem",
                "PLN",
                [new EntryLineInputDto(directGhostId, 3500)]));

        Assert.Equal(directGhostGroupId, created.GroupId);
        Assert.Equal(userMemberId, created.Current.PayerMemberId);
        var line = Assert.Single(created.Current.Lines);
        Assert.Equal(directGhostId, line.MemberId);
        Assert.Equal(3500, line.OriginalAmount);
        Assert.Equal(3500, line.AmountPln);
    }

    [Fact]
    public async Task Test11_GroupSummary_SimplifiesDebtsAcrossMembersAndExcludesZeroBalances()
    {
        // A pays 100.00 PLN for B -> B owes A 100.00
        await service.CreateEntryAsync(
            accountAId,
            groupId,
            new CreateEntryDto("EXPENSE", "sum-1", memberAId, "Kolacja", "PLN", [new EntryLineInputDto(memberBId, 10000)]));

        // B pays 100.00 PLN for Ghost -> Ghost owes B 100.00
        // Simplified: B is 0, Ghost owes A 100.00
        await service.CreateEntryAsync(
            accountBId,
            groupId,
            new CreateEntryDto("EXPENSE", "sum-2", memberBId, "Kino", "PLN", [new EntryLineInputDto(ghostMemberId, 10000)]));

        var summaryA = await service.GetGroupSummaryAsync(accountAId, groupId);
        Assert.Equal(groupId, summaryA.GroupId);
        Assert.Equal(10000, summaryA.MyBalancePln);
        var ghostRow = Assert.Single(summaryA.MemberBalances);
        Assert.Equal(ghostMemberId, ghostRow.MemberId);
        Assert.Null(ghostRow.AccountId);
        Assert.Equal("Janek (duch)", ghostRow.DisplayName);
        Assert.Equal(10000, ghostRow.BalancePln);

        var summaryB = await service.GetGroupSummaryAsync(accountBId, groupId);
        Assert.Equal(0, summaryB.MyBalancePln);
        Assert.Empty(summaryB.MemberBalances);
    }

    [Fact]
    public async Task Test12_GroupSummary_UsesLatestRevisionIgnoresArchivedAndAppliesSettlement()
    {
        // A pays 50.00 PLN for B, then revises to 80.00 PLN
        var entry1 = await service.CreateEntryAsync(
            accountAId,
            groupId,
            new CreateEntryDto("EXPENSE", "sum-r1", memberAId, "Zakupy", "PLN", [new EntryLineInputDto(memberBId, 5000)]));

        await service.ReviseEntryAsync(
            accountAId,
            entry1.Id,
            new ReviseEntryDto(1, memberAId, "Zakupy korekta", "PLN", [new EntryLineInputDto(memberBId, 8000)]));

        // Entry that gets archived -> must not affect balance
        var archivedEntry = await service.CreateEntryAsync(
            accountAId,
            groupId,
            new CreateEntryDto("EXPENSE", "sum-r2", memberAId, "Pomyłka", "PLN", [new EntryLineInputDto(memberBId, 99900)]));
        await service.ArchiveEntryAsync(accountAId, archivedEntry.Id, new ArchiveEntryDto(1));

        // B settles 30.00 PLN back to A -> B still owes A 50.00 PLN
        await service.CreateEntryAsync(
            accountBId,
            groupId,
            new CreateEntryDto("SETTLEMENT", "sum-r3", memberBId, null, "PLN", [new EntryLineInputDto(memberAId, 3000)]));

        var summaryA = await service.GetGroupSummaryAsync(accountAId, groupId);
        Assert.Equal(5000, summaryA.MyBalancePln);
        var bRow = Assert.Single(summaryA.MemberBalances);
        Assert.Equal(memberBId, bRow.MemberId);
        Assert.Equal(accountBId, bRow.AccountId);
        Assert.Equal("Bartek", bRow.DisplayName);
        Assert.Equal(5000, bRow.BalancePln);

        var summaryB = await service.GetGroupSummaryAsync(accountBId, groupId);
        Assert.Equal(-5000, summaryB.MyBalancePln);
        var aRow = Assert.Single(summaryB.MemberBalances);
        Assert.Equal(memberAId, aRow.MemberId);
        Assert.Equal(accountAId, aRow.AccountId);
        Assert.Equal("Alicja", aRow.DisplayName);
        Assert.Equal(-5000, aRow.BalancePln);
    }

    [Fact]
    public async Task Test13_GroupSummary_EmptyGroup_ReturnsZeroAndEmptyList()
    {
        var summary = await service.GetGroupSummaryAsync(accountAId, groupId);
        Assert.Equal(groupId, summary.GroupId);
        Assert.Equal(0, summary.MyBalancePln);
        Assert.Empty(summary.MemberBalances);
    }

    private sealed class FakeGroupsModuleApi : IGroupsModuleApi
    {
        private readonly Dictionary<Guid, GroupInfoDto> groups = [];

        public void AddGroup(GroupInfoDto group) => groups[group.Id] = group;

        public Task<bool> IsMemberAsync(Guid groupId, Guid accountId, CancellationToken ct = default)
            => Task.FromResult(groups.TryGetValue(groupId, out var g) && g.Members.Any(m => m.AccountId == accountId));

        public Task<Guid?> GetDirectGroupIdAsync(Guid accountAId, Guid accountBId, CancellationToken ct = default)
            => Task.FromResult<Guid?>(null);

        public Task<GroupInfoDto?> GetGroupInfoAsync(Guid groupId, CancellationToken ct = default)
            => Task.FromResult(groups.GetValueOrDefault(groupId));
    }

    private sealed class FakeCurrencyModuleApi : ICurrencyModuleApi
    {
        private readonly Dictionary<string, CurrencyDto> currencies = new(StringComparer.OrdinalIgnoreCase)
        {
            ["PLN"] = new("PLN", "Polish Zloty", "zł", 2),
            ["EUR"] = new("EUR", "Euro", "€", 2),
            ["USD"] = new("USD", "US Dollar", "$", 2),
            ["JPY"] = new("JPY", "Japanese Yen", "¥", 0)
        };

        private readonly Dictionary<string, decimal> rates = new(StringComparer.OrdinalIgnoreCase);

        public int CallCount { get; private set; }

        public void SetRate(string currency, decimal rate) => rates[currency] = rate;

        public IReadOnlyList<CurrencyDto> GetSupportedCurrencies() => currencies.Values.ToList();

        public CurrencyDto? GetCurrency(string code)
            => string.IsNullOrWhiteSpace(code) ? null : currencies.GetValueOrDefault(code.Trim());

        public bool IsSupported(string code) => GetCurrency(code) is not null;

        public Task<decimal> GetRateToPlnAsync(string currency, CancellationToken ct = default)
        {
            CallCount++;
            if (!rates.TryGetValue(currency, out var rate))
                throw new ExchangeRateUnavailableException(currency, "No rate configured in test.");

            return Task.FromResult(rate);
        }
    }

    private sealed class FakeClock(DateTime now) : IClock
    {
        private DateTime now = now;

        public DateTime UtcNow() => now;

        public void Advance(TimeSpan delta) => now = now.Add(delta);
    }
}
