using OweMe.Modules.Friends.Core.DTOs;
using OweMe.Modules.Friends.Core.Exceptions;
using OweMe.Modules.Friends.Core.Options;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Modules.Friends.Core.Services;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Messages;
using OweMe.Shared.Abstractions.Time;

namespace OweMe.Modules.Friends.Core.Commands;

internal record RedeemQrTokenCommand(AccountId CurrentAccountId, string Token) : IMessage<QrFriendDto>;

internal sealed class RedeemQrTokenCommandHandler(
    IAccountRepository accountRepository,
    IFriendInviteTokenRepository tokenRepository,
    FriendshipCreator friendshipCreator,
    IFriendsUnitOfWork unitOfWork,
    IClock clock,
    QrInviteOptions qrInviteOptions) : IMessageHandler<RedeemQrTokenCommand, QrFriendDto>
{
    public async Task<QrFriendDto> HandleAsync(RedeemQrTokenCommand message, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(message.Token))
            throw new InvalidOrExpiredQrTokenException();

        var tokenHash = QrInviteTokenCrypto.ComputeTokenHash(message.Token);
        var now = clock.UtcNow();
        var gracePeriod = TimeSpan.FromSeconds(qrInviteOptions.GracePeriodSeconds);

        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);

        var issuerAccountId = await tokenRepository.TryConsumeTokenAsync(tokenHash, now, gracePeriod, ct);
        if (issuerAccountId is null)
        {
            await transaction.RollbackAsync(ct);
            throw new InvalidOrExpiredQrTokenException();
        }

        if (issuerAccountId == message.CurrentAccountId)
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

        var (_, alreadyExisted) = await friendshipCreator.CreateIfNotExistsAsync(
            message.CurrentAccountId,
            issuerAccountId,
            ct);

        if (!alreadyExisted)
            await unitOfWork.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        return new QrFriendDto(issuerAccount.Id, issuerAccount.DisplayName, alreadyExisted);
    }
}
