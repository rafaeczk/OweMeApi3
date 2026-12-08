using OweMe.Modules.Accounts.Contracts.Events;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Friends.Core.Events.External;

internal class AccountProfileUpdatedHandler(
    IAccountRepository accountRepository,
    IFriendsUnitOfWork unitOfWork) : IIntegrationEventHandler<AccountProfileUpdated>
{
    private readonly IAccountRepository accountRepository = accountRepository;
    private readonly IFriendsUnitOfWork unitOfWork = unitOfWork;

    public async Task HandleAsync(AccountProfileUpdated message, CancellationToken ct)
    {
        var account = await accountRepository.GetAsync(message.Id, ct);
        if (account is null)
            return;

        account.Update(message.Email, message.DisplayName);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
