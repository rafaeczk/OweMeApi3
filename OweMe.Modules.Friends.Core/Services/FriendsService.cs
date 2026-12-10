using System.Security.Cryptography;
using System.Text;
using OweMe.Modules.Friends.Contracts.Events;
using OweMe.Modules.Friends.Core.DTOs;
using OweMe.Modules.Friends.Core.Entities;
using OweMe.Modules.Friends.Core.Exceptions;
using OweMe.Modules.Friends.Core.Options;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Modules.Friends.Core.Specifications;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;
using OweMe.Shared.Abstractions.Time;

namespace OweMe.Modules.Friends.Core.Services;

internal class FriendsService(
    IAccountRepository accountRepository,
    IFriendshipRepository friendshipRepository,
    IFriendInviteTokenRepository tokenRepository,
    IOutboxMessagesRepository outboxRepository,
    IFriendsUnitOfWork unitOfWork,
    IClock clock,
    QrInviteOptions qrInviteOptions) : IFriendsService
{
    private readonly IAccountRepository accountRepository = accountRepository;
    private readonly IFriendshipRepository friendshipRepository = friendshipRepository;
    private readonly IFriendInviteTokenRepository tokenRepository = tokenRepository;
    private readonly IOutboxMessagesRepository outboxRepository = outboxRepository;
    private readonly IFriendsUnitOfWork unitOfWork = unitOfWork;
    private readonly IClock clock = clock;
    private readonly QrInviteOptions qrInviteOptions = qrInviteOptions;

    public async Task<FriendDto> AddFriendByEmailAsync(AccountId currentAccountId, string email, CancellationToken ct = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var targetAccount = await accountRepository.GetByEmailAsync(normalizedEmail, ct);

        if (targetAccount is null)
            throw new FriendAccountNotFoundException();

        if (targetAccount.Id == currentAccountId)
            throw new CannotAddSelfAsFriendException();

        var (friendship, alreadyExisted) = await CreateFriendshipIfNotExistsAsync(currentAccountId, targetAccount.Id, ct);
        if (alreadyExisted)
            throw new AlreadyFriendsException();

        await unitOfWork.SaveChangesAsync(ct);

        return new FriendDto(
            targetAccount.Id,
            targetAccount.Email,
            targetAccount.DisplayName,
            friendship.DirectGroupId?.Value,
            friendship.CreatedAt);
    }

    public async Task<QrTokenDto> GenerateQrTokenAsync(AccountId currentAccountId, CancellationToken ct = default)
    {
        var issuerAccount = await accountRepository.GetAsync(currentAccountId, ct);
        if (issuerAccount is null)
            throw new FriendAccountNotFoundException();

        var now = clock.UtcNow();
        var expiresAt = now.AddSeconds(qrInviteOptions.TokenLifetimeSeconds);
        var token = GenerateSecureToken();
        var tokenHash = ComputeTokenHash(token);

        await tokenRepository.InvalidateActiveTokensAsync(currentAccountId, now, ct);
        await tokenRepository.CreateAsync(FriendInviteToken.Create(currentAccountId, tokenHash, now, expiresAt), ct);
        await unitOfWork.SaveChangesAsync(ct);

        return new QrTokenDto(token, expiresAt);
    }

    public async Task<QrFriendDto> RedeemQrTokenAsync(AccountId currentAccountId, string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOrExpiredQrTokenException();

        var tokenHash = ComputeTokenHash(token);
        var now = clock.UtcNow();
        var gracePeriod = TimeSpan.FromSeconds(qrInviteOptions.GracePeriodSeconds);

        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);

        var issuerAccountId = await tokenRepository.TryConsumeTokenAsync(tokenHash, now, gracePeriod, ct);
        if (issuerAccountId is null)
        {
            await transaction.RollbackAsync(ct);
            throw new InvalidOrExpiredQrTokenException();
        }

        if (issuerAccountId == currentAccountId)
        {
            await transaction.RollbackAsync(ct);
            throw new CannotAddSelfAsFriendException();
        }

        var issuerAccount = await accountRepository.GetAsync(issuerAccountId, ct);
        if (issuerAccount is null)
        {
            await transaction.RollbackAsync(ct);
            throw new InvalidOrExpiredQrTokenException();
        }

        var (_, alreadyExisted) = await CreateFriendshipIfNotExistsAsync(currentAccountId, issuerAccountId, ct);
        if (!alreadyExisted)
            await unitOfWork.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        return new QrFriendDto(issuerAccount.Id, issuerAccount.DisplayName, alreadyExisted);
    }

    private async Task<(Friendship Friendship, bool AlreadyExisted)> CreateFriendshipIfNotExistsAsync(
        AccountId firstAccountId,
        AccountId secondAccountId,
        CancellationToken ct)
    {
        var existing = await friendshipRepository.GetAsync(firstAccountId, secondAccountId, ct);
        if (existing is not null)
            return (existing, true);

        var friendship = Friendship.Create(firstAccountId, secondAccountId, clock.UtcNow());

        await friendshipRepository.CreateAsync(friendship, ct);
        await outboxRepository.CreateAsync(new FriendshipCreated(friendship.AccountAId, friendship.AccountBId, friendship.CreatedAt));

        return (friendship, false);
    }

    private static string GenerateSecureToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static string ComputeTokenHash(string token)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hashBytes);
    }

    public async Task<PagedResult<FriendDto>> GetFriendsAsync(AccountId currentAccountId, FriendsQueryDto query, CancellationToken ct = default)
    {
        var pageNumber = Math.Max(query.PageNumber ?? 1, 1);
        var pageSize = Math.Clamp(query.PageSize ?? 10, 1, 100);
        var pagination = new PaginationParams(pageNumber, pageSize);

        var specification = new FriendsSpecification(currentAccountId, query, pagination);
        var result = await friendshipRepository.BrowseAsync(specification, pagination, ct);

        var items = result.Items.Select(f =>
        {
            var friend = f.GetFriendAccount(currentAccountId);
            return new FriendDto(friend.Id, friend.Email, friend.DisplayName, f.DirectGroupId?.Value, f.CreatedAt);
        }).ToList();

        return new PagedResult<FriendDto>
        {
            Items = items,
            CurrentPage = result.CurrentPage,
            TotalPages = result.TotalPages
        };
    }
}
