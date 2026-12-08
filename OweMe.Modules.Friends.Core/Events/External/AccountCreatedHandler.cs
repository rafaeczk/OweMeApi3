using OweMe.Modules.Accounts.Contracts.Events;
using OweMe.Modules.Friends.Core.Entities;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Friends.Core.Events.External;

internal class AccountCreatedHandler(
    IAccountRepository accountRepository,
    IFriendsUnitOfWork unitOfWork) : IIntegrationEventHandler<AccountCreated>
{
    private readonly IAccountRepository accountRepository = accountRepository;
    private readonly IFriendsUnitOfWork unitOfWork = unitOfWork;

    public async Task HandleAsync(AccountCreated message, CancellationToken ct)
    {
        var existing = await accountRepository.GetAsync(message.Id, ct);
        if (existing is not null)
            return;

        var account = Account.Create(message.Id, message.Email, message.DisplayName);
        await accountRepository.CreateAsync(account, ct);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
