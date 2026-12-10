using OweMe.Modules.Friends.Core.DTOs;
using OweMe.Modules.Friends.Core.Exceptions;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Modules.Friends.Core.Services;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Messages;

namespace OweMe.Modules.Friends.Core.Commands;

internal record AddFriendByEmailCommand(AccountId CurrentAccountId, string Email) : IMessage<FriendDto>;

internal sealed class AddFriendByEmailCommandHandler(
    IAccountRepository accountRepository,
    FriendshipCreator friendshipCreator,
    IFriendsUnitOfWork unitOfWork) : IMessageHandler<AddFriendByEmailCommand, FriendDto>
{
    public async Task<FriendDto> HandleAsync(AddFriendByEmailCommand message, CancellationToken ct)
    {
        var normalizedEmail = message.Email.Trim().ToLowerInvariant();
        var targetAccount = await accountRepository.GetByEmailAsync(normalizedEmail, ct)
            ?? throw new FriendAccountNotFoundException();

        if (targetAccount.Id == message.CurrentAccountId)
            throw new CannotAddSelfAsFriendException();

        var (friendship, alreadyExisted) = await friendshipCreator.CreateIfNotExistsAsync(
            message.CurrentAccountId,
            targetAccount.Id,
            ct);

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
}
