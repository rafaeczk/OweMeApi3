using System.Net;
using System.Reflection;
using System.Text;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Friends.Api.Controllers;
using OweMe.Modules.Friends.Contracts.Events;
using OweMe.Modules.Friends.Core.DAL;
using OweMe.Modules.Friends.Core.DAL.Repositories;
using OweMe.Modules.Friends.Core.DTOs;
using OweMe.Modules.Friends.Core.Entities;
using OweMe.Modules.Friends.Core.Exceptions;
using OweMe.Modules.Friends.Core.Options;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Modules.Friends.Core.Services;
using OweMe.Modules.Groups.Core.DAL;
using OweMe.Modules.Groups.Core.DAL.Repositories;
using OweMe.Modules.Groups.Core.Events.External;
using OweMe.Shared.Abstractions.Contexts;
using OweMe.Shared.Abstractions.Errors;
using OweMe.Shared.Abstractions.Events;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Time;
using OweMe.Shared.Infrastructure.Errors;
using OweMe.Shared.Infrastructure.Modules;
using Xunit;
using FriendsAccount = OweMe.Modules.Friends.Core.Entities.Account;
using FriendsAccountRepo = OweMe.Modules.Friends.Core.DAL.Repositories.AccountRepository;
using FriendsOutboxRepo = OweMe.Modules.Friends.Core.DAL.Repositories.OutboxMessagesRepository;
using GroupsAccount = OweMe.Modules.Groups.Core.Entities.Account;
using GroupsOutboxRepo = OweMe.Modules.Groups.Core.DAL.Repositories.OutboxMessagesRepository;

namespace OweMe.Modules.Friends.Tests;

public sealed class FriendsQrInviteTests : IDisposable
{
    private readonly SqliteConnection friendsConnection;
    private readonly SqliteConnection groupsConnection;
    private readonly FriendsDbContext friendsDb;
    private readonly GroupsDbContext groupsDb;
    private readonly FakeClock clock;
    private readonly IModuleSerializer serializer;
    private readonly QrInviteOptions qrOptions;
    private readonly FriendsService friendsService;
    private readonly FriendshipCreatedHandler groupsHandler;

    private readonly AccountId aliceId = new(Guid.NewGuid());
    private readonly AccountId bobId = new(Guid.NewGuid());
    private readonly AccountId charlieId = new(Guid.NewGuid());

    public FriendsQrInviteTests()
    {
        friendsConnection = new SqliteConnection("DataSource=:memory:");
        friendsConnection.Open();
        friendsDb = new FriendsDbContext(new DbContextOptionsBuilder<FriendsDbContext>()
            .UseSqlite(friendsConnection)
            .Options);
        friendsDb.Database.EnsureCreated();

        groupsConnection = new SqliteConnection("DataSource=:memory:");
        groupsConnection.Open();
        groupsDb = new GroupsDbContext(new DbContextOptionsBuilder<GroupsDbContext>()
            .UseSqlite(groupsConnection)
            .Options);
        groupsDb.Database.EnsureCreated();

        clock = new FakeClock(new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc));
        serializer = new TestModuleSerializer();
        qrOptions = new QrInviteOptions { TokenLifetimeSeconds = 30, GracePeriodSeconds = 5 };

        SeedAccounts();

        friendsService = CreateFriendsService(friendsDb, new FriendsOutboxRepo(friendsDb, clock, serializer));
        groupsHandler = new FriendshipCreatedHandler(
            new GroupRepository(groupsDb),
            new GroupsOutboxRepo(groupsDb, clock, serializer),
            new GroupsUnitOfWork(groupsDb));
    }

    public void Dispose()
    {
        friendsDb.Dispose();
        friendsConnection.Dispose();
        groupsDb.Dispose();
        groupsConnection.Dispose();
    }

    private void SeedAccounts()
    {
        friendsDb.Accounts.AddRange(
            FriendsAccount.Create(aliceId, "alice@example.com", "Alice"),
            FriendsAccount.Create(bobId, "bob@example.com", "Bob"),
            FriendsAccount.Create(charlieId, "charlie@example.com", "Charlie"));
        friendsDb.SaveChanges();

        groupsDb.Accounts.AddRange(
            GroupsAccount.Create(aliceId, "alice@example.com", "Alice"),
            GroupsAccount.Create(bobId, "bob@example.com", "Bob"),
            GroupsAccount.Create(charlieId, "charlie@example.com", "Charlie"));
        groupsDb.SaveChanges();
    }

    private FriendsService CreateFriendsService(FriendsDbContext db, IOutboxMessagesRepository outboxRepo)
        => new(
            new FriendsAccountRepo(db),
            new FriendshipRepository(db),
            new FriendInviteTokenRepository(db),
            outboxRepo,
            new FriendsUnitOfWork(db),
            clock,
            qrOptions);

    private async Task<int> ProcessFriendsOutboxAsync()
    {
        var outboxRepo = new FriendsOutboxRepo(friendsDb, clock, serializer);
        var messages = await outboxRepo.BrowseUnprocessedAsync(20);
        foreach (var msg in messages)
        {
            if (msg.Type == nameof(FriendshipCreated))
            {
                var @event = serializer.Deserialize<FriendshipCreated>(Encoding.UTF8.GetBytes(msg.Content))!;
                await groupsHandler.HandleAsync(@event, CancellationToken.None);
                await outboxRepo.MarkAsProcessedAsync(msg.Id);
            }
        }
        return messages.Count;
    }

    [Fact]
    public async Task Test01_ValidToken_CreatesFriendshipPublishesOneEventAndCreatesDirectGroup()
    {
        var qr = await friendsService.GenerateQrTokenAsync(aliceId);

        var result = await friendsService.RedeemQrTokenAsync(bobId, qr.Token);

        Assert.Equal(aliceId.Value, result.Id);
        Assert.Equal("Alice", result.DisplayName);
        Assert.False(result.AlreadyFriends);

        var friendships = await friendsDb.Friendships.ToListAsync();
        Assert.Single(friendships);
        Assert.True(friendships[0].AccountAId.Value.CompareTo(friendships[0].AccountBId.Value) < 0);

        var outboxMessages = await friendsDb.OutboxMessages.ToListAsync();
        Assert.Single(outboxMessages);
        Assert.Equal(nameof(FriendshipCreated), outboxMessages[0].Type);

        var processed = await ProcessFriendsOutboxAsync();
        Assert.Equal(1, processed);

        var directGroup = await new GroupRepository(groupsDb).GetDirectBetweenUsersAsync(aliceId, bobId);
        Assert.NotNull(directGroup);
        Assert.Equal(2, directGroup.Members.Count);
        Assert.Contains(directGroup.Members, m => m.AccountId is not null && m.AccountId == aliceId);
        Assert.Contains(directGroup.Members, m => m.AccountId is not null && m.AccountId == bobId);
    }

    [Fact]
    public async Task Test02_SameTokenUsedTwice_Returns410()
    {
        var qr = await friendsService.GenerateQrTokenAsync(aliceId);
        await friendsService.RedeemQrTokenAsync(bobId, qr.Token);

        var ex = await Assert.ThrowsAsync<InvalidOrExpiredQrTokenException>(() =>
            friendsService.RedeemQrTokenAsync(charlieId, qr.Token));

        Assert.Equal(HttpStatusCode.Gone, ex.StatusCode);
    }

    [Fact]
    public async Task Test03_ExpiredTokenAfterGracePeriod_Returns410()
    {
        var qr = await friendsService.GenerateQrTokenAsync(aliceId);

        // Within grace period (30s lifetime + 4s < 35s) -> still valid
        clock.Advance(TimeSpan.FromSeconds(34));
        var okQr = await friendsService.GenerateQrTokenAsync(charlieId);

        // Advance past lifetime + grace (35s total) for alice's token
        clock.Advance(TimeSpan.FromSeconds(1));
        var ex = await Assert.ThrowsAsync<InvalidOrExpiredQrTokenException>(() =>
            friendsService.RedeemQrTokenAsync(bobId, qr.Token));

        Assert.Equal(HttpStatusCode.Gone, ex.StatusCode);

        // Charlie's token is still valid (only 1s old)
        var charlieResult = await friendsService.RedeemQrTokenAsync(bobId, okQr.Token);
        Assert.Equal(charlieId.Value, charlieResult.Id);
    }

    [Fact]
    public async Task Test04_NonExistentToken_ReturnsSameResponseAsExpired()
    {
        var qr = await friendsService.GenerateQrTokenAsync(aliceId);
        clock.Advance(TimeSpan.FromSeconds(36));

        var expiredEx = await Assert.ThrowsAsync<InvalidOrExpiredQrTokenException>(() =>
            friendsService.RedeemQrTokenAsync(bobId, qr.Token));
        var missingEx = await Assert.ThrowsAsync<InvalidOrExpiredQrTokenException>(() =>
            friendsService.RedeemQrTokenAsync(bobId, "completely-invalid-nonexistent-token"));

        Assert.Equal(HttpStatusCode.Gone, expiredEx.StatusCode);
        Assert.Equal(expiredEx.StatusCode, missingEx.StatusCode);
        Assert.Equal(expiredEx.Message, missingEx.Message);
    }

    [Fact]
    public async Task Test05_RedeemOwnToken_Returns400AndDoesNotConsumeToken()
    {
        var qr = await friendsService.GenerateQrTokenAsync(aliceId);

        var ex = await Assert.ThrowsAsync<CannotAddSelfAsFriendException>(() =>
            friendsService.RedeemQrTokenAsync(aliceId, qr.Token));

        Assert.Equal(HttpStatusCode.BadRequest, ex.StatusCode);

        var storedToken = await friendsDb.FriendInviteTokens.SingleAsync();
        Assert.Null(storedToken.UsedAt);

        // Bob can still redeem the unconsumed token
        var result = await friendsService.RedeemQrTokenAsync(bobId, qr.Token);
        Assert.Equal(aliceId.Value, result.Id);
    }

    [Fact]
    public async Task Test06_AlreadyFriends_Returns200WithAlreadyFriendsTrueAndNoDuplicates()
    {
        await friendsService.AddFriendByEmailAsync(aliceId, "bob@example.com");
        var initialOutboxCount = await friendsDb.OutboxMessages.CountAsync();

        var qr = await friendsService.GenerateQrTokenAsync(aliceId);
        var result = await friendsService.RedeemQrTokenAsync(bobId, qr.Token);

        Assert.Equal(aliceId.Value, result.Id);
        Assert.Equal("Alice", result.DisplayName);
        Assert.True(result.AlreadyFriends);

        Assert.Equal(1, await friendsDb.Friendships.CountAsync());
        Assert.Equal(initialOutboxCount, await friendsDb.OutboxMessages.CountAsync());
    }

    [Fact]
    public async Task Test07_TwoConcurrentRedeemsOfSameToken_ExactlyOneSucceeds()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"oweme_friends_conc_{Guid.NewGuid():N}.db");
        try
        {
            var connStr = $"Data Source={dbPath};Pooling=false";
            await using (var setupDb = new FriendsDbContext(new DbContextOptionsBuilder<FriendsDbContext>().UseSqlite(connStr).Options))
            {
                await setupDb.Database.EnsureCreatedAsync();
                setupDb.Accounts.AddRange(
                    FriendsAccount.Create(aliceId, "alice@example.com", "Alice"),
                    FriendsAccount.Create(bobId, "bob@example.com", "Bob"),
                    FriendsAccount.Create(charlieId, "charlie@example.com", "Charlie"));
                await setupDb.SaveChangesAsync();

                var setupService = CreateFriendsService(setupDb, new FriendsOutboxRepo(setupDb, clock, serializer));
                var qr = await setupService.GenerateQrTokenAsync(aliceId);

                await using var db1 = new FriendsDbContext(new DbContextOptionsBuilder<FriendsDbContext>().UseSqlite(connStr).Options);
                await using var db2 = new FriendsDbContext(new DbContextOptionsBuilder<FriendsDbContext>().UseSqlite(connStr).Options);

                // Ensure SQLite busy timeout so concurrent transactions wait for lock instead of failing immediately
                await db1.Database.ExecuteSqlRawAsync("PRAGMA busy_timeout = 5000;");
                await db2.Database.ExecuteSqlRawAsync("PRAGMA busy_timeout = 5000;");

                var svc1 = CreateFriendsService(db1, new FriendsOutboxRepo(db1, clock, serializer));
                var svc2 = CreateFriendsService(db2, new FriendsOutboxRepo(db2, clock, serializer));

                var t1 = Task.Run(async () =>
                {
                    try { await svc1.RedeemQrTokenAsync(bobId, qr.Token); return true; }
                    catch (InvalidOrExpiredQrTokenException) { return false; }
                });

                var t2 = Task.Run(async () =>
                {
                    try { await svc2.RedeemQrTokenAsync(charlieId, qr.Token); return true; }
                    catch (InvalidOrExpiredQrTokenException) { return false; }
                });

                var results = await Task.WhenAll(t1, t2);
                Assert.Single(results, r => r);
                Assert.Single(results, r => !r);
            }
        }
        finally
        {
            if (File.Exists(dbPath))
                File.Delete(dbPath);
        }
    }

    [Fact]
    public async Task Test08_GeneratingNewToken_InvalidatesPreviousToken()
    {
        var first = await friendsService.GenerateQrTokenAsync(aliceId);
        clock.Advance(TimeSpan.FromSeconds(1));
        var second = await friendsService.GenerateQrTokenAsync(aliceId);

        // Even after advancing past grace period from first's invalidated ExpiresAt (now)
        clock.Advance(TimeSpan.FromSeconds(6));

        var ex = await Assert.ThrowsAsync<InvalidOrExpiredQrTokenException>(() =>
            friendsService.RedeemQrTokenAsync(bobId, first.Token));
        Assert.Equal(HttpStatusCode.Gone, ex.StatusCode);

        var ok = await friendsService.RedeemQrTokenAsync(bobId, second.Token);
        Assert.Equal(aliceId.Value, ok.Id);
    }

    [Fact]
    public async Task Test09_DatabaseStoresOnlyTokenHash_NeverPlaintextToken()
    {
        var qr = await friendsService.GenerateQrTokenAsync(aliceId);

        var stored = await friendsDb.FriendInviteTokens.SingleAsync();
        Assert.NotEqual(qr.Token, stored.TokenHash);
        Assert.DoesNotContain(qr.Token, stored.TokenHash, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(64, stored.TokenHash.Length);
    }

    [Fact]
    public void Test10_UnauthenticatedUser_IsRejectedOnBothQrEndpoints()
    {
        var controllerType = typeof(FriendsController);
        var classAuth = controllerType.GetCustomAttribute<AuthorizeAttribute>(inherit: true);
        Assert.NotNull(classAuth);

        var generateMethod = controllerType.GetMethod(nameof(FriendsController.GenerateQrToken))!;
        var redeemMethod = controllerType.GetMethod(nameof(FriendsController.RedeemQrToken))!;

        Assert.Null(generateMethod.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.Null(redeemMethod.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Fact]
    public async Task Test11_ExistingEmailPathBehavior_RemainsIdentical()
    {
        var added = await friendsService.AddFriendByEmailAsync(aliceId, "  BOB@example.com  ");
        Assert.Equal(bobId.Value, added.Id);
        Assert.Equal("bob@example.com", added.Email);
        Assert.Equal("Bob", added.DisplayName);

        await Assert.ThrowsAsync<AlreadyFriendsException>(() =>
            friendsService.AddFriendByEmailAsync(aliceId, "bob@example.com"));

        await Assert.ThrowsAsync<FriendAccountNotFoundException>(() =>
            friendsService.AddFriendByEmailAsync(aliceId, "missing@example.com"));

        await Assert.ThrowsAsync<CannotAddSelfAsFriendException>(() =>
            friendsService.AddFriendByEmailAsync(aliceId, "alice@example.com"));
    }

    [Fact]
    public async Task Test12_GroupEventHandlerExecutedTwice_CreatesSingleDirectGroup()
    {
        var qr = await friendsService.GenerateQrTokenAsync(aliceId);
        await friendsService.RedeemQrTokenAsync(bobId, qr.Token);

        var msg = await friendsDb.OutboxMessages.SingleAsync();
        var @event = serializer.Deserialize<FriendshipCreated>(Encoding.UTF8.GetBytes(msg.Content))!;

        await groupsHandler.HandleAsync(@event, CancellationToken.None);
        await groupsHandler.HandleAsync(@event, CancellationToken.None);

        var directGroups = await groupsDb.Groups.ToListAsync();
        Assert.Single(directGroups);
        Assert.NotNull(directGroups[0].DirectPairKey);
    }

    [Fact]
    public async Task Test13_WhenGroupHandlerFails_FriendshipStillExistsAndRetryCreatesGroup()
    {
        var qr = await friendsService.GenerateQrTokenAsync(aliceId);
        await friendsService.RedeemQrTokenAsync(bobId, qr.Token);

        var msg = await friendsDb.OutboxMessages.SingleAsync();
        var @event = serializer.Deserialize<FriendshipCreated>(Encoding.UTF8.GetBytes(msg.Content))!;

        var failingHandler = new FriendshipCreatedHandler(
            new GroupRepository(groupsDb),
            new GroupsOutboxRepo(groupsDb, clock, serializer),
            new FailingGroupsUnitOfWork());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            failingHandler.HandleAsync(@event, CancellationToken.None));

        // Simulate fresh DI scope on retry (clear failed tracked entities)
        groupsDb.ChangeTracker.Clear();

        // Friendship still exists and group was not created yet
        Assert.Equal(1, await friendsDb.Friendships.CountAsync());
        Assert.Empty(await groupsDb.Groups.ToListAsync());

        // Retry with working handler succeeds
        await ProcessFriendsOutboxAsync();
        var directGroup = await new GroupRepository(groupsDb).GetDirectBetweenUsersAsync(aliceId, bobId);
        Assert.NotNull(directGroup);
    }

    [Fact]
    public async Task Test14_WhenOutboxPublishFails_NoFriendshipAndTokenRemainsUnconsumed()
    {
        var qr = await friendsService.GenerateQrTokenAsync(aliceId);
        var failingService = CreateFriendsService(friendsDb, new FailingOutboxRepository());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            failingService.RedeemQrTokenAsync(bobId, qr.Token));

        friendsDb.ChangeTracker.Clear();

        Assert.Empty(await friendsDb.Friendships.ToListAsync());
        var storedToken = await friendsDb.FriendInviteTokens.SingleAsync();
        Assert.Null(storedToken.UsedAt);

        // Token can still be redeemed afterwards
        var result = await friendsService.RedeemQrTokenAsync(bobId, qr.Token);
        Assert.Equal(aliceId.Value, result.Id);
    }

    private sealed class FakeClock(DateTime initialUtcNow) : IClock
    {
        private DateTime utcNow = initialUtcNow;
        public DateTime UtcNow() => utcNow;
        public void Advance(TimeSpan delta) => utcNow = utcNow.Add(delta);
    }

    private sealed class FailingOutboxRepository : IOutboxMessagesRepository
    {
        public Task CreateAsync<Event>(Event @event) where Event : INotification
            => throw new InvalidOperationException("Simulated outbox failure.");

        public Task<List<IOutboxMessageDto>> BrowseUnprocessedAsync(int batchSize)
            => Task.FromResult(new List<IOutboxMessageDto>());

        public Task MarkAsProcessedAsync(Guid id) => Task.CompletedTask;
    }

    private sealed class TestModuleSerializer : IModuleSerializer
    {
        public byte[] Serialize<T>(T value)
            => System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(value);

        public T Deserialize<T>(byte[] value)
            => System.Text.Json.JsonSerializer.Deserialize<T>(value)!;

        public object Deserialize(byte[] value, Type type)
            => System.Text.Json.JsonSerializer.Deserialize(value, type)!;
    }

    private sealed class FailingGroupsUnitOfWork : OweMe.Modules.Groups.Core.Repositories.IGroupsUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken ct = default)
            => throw new InvalidOperationException("Simulated groups DB failure.");
    }
}
