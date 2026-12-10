using OweMe.Modules.Friends.Core.DTOs;
using OweMe.Modules.Friends.Core.Entities;
using OweMe.Modules.Friends.Core.Exceptions;
using OweMe.Modules.Friends.Core.Options;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Modules.Friends.Core.Services;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Messages;
using OweMe.Shared.Abstractions.Time;

namespace OweMe.Modules.Friends.Core.Commands;

internal record GenerateQrTokenCommand(AccountId CurrentAccountId) : IMessage<QrTokenDto>;

internal sealed class GenerateQrTokenCommandHandler(
    IAccountRepository accountRepository,
    IFriendInviteTokenRepository tokenRepository,
    IFriendsUnitOfWork unitOfWork,
    IClock clock,
    QrInviteOptions qrInviteOptions) : IMessageHandler<GenerateQrTokenCommand, QrTokenDto>
{
    public async Task<QrTokenDto> HandleAsync(GenerateQrTokenCommand message, CancellationToken ct)
    {
        var issuerAccount = await accountRepository.GetAsync(message.CurrentAccountId, ct);
        if (issuerAccount is null)
            throw new FriendAccountNotFoundException();

        var now = clock.UtcNow();
        var expiresAt = now.AddSeconds(qrInviteOptions.TokenLifetimeSeconds);
        var token = QrInviteTokenCrypto.GenerateSecureToken();
        var tokenHash = QrInviteTokenCrypto.ComputeTokenHash(token);

        await tokenRepository.InvalidateActiveTokensAsync(message.CurrentAccountId, now, ct);
        await tokenRepository.CreateAsync(FriendInviteToken.Create(message.CurrentAccountId, tokenHash, now, expiresAt), ct);
        await unitOfWork.SaveChangesAsync(ct);

        return new QrTokenDto(token, expiresAt);
    }
}
