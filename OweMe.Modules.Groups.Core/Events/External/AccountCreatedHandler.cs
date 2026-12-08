using OweMe.Modules.Accounts.Contracts.Events;
using OweMe.Modules.Groups.Core.Entities;
using OweMe.Modules.Groups.Core.Repositories;
using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Groups.Core.Events.External;

internal class AccountCreatedHandler(
    IAccountRepository accountRepository,
    IGroupsUnitOfWork unitOfWork) : IIntegrationEventHandler<AccountCreated>
{
    private readonly IAccountRepository accountRepository = accountRepository;
    private readonly IGroupsUnitOfWork unitOfWork = unitOfWork;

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
