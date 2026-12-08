using OweMe.Modules.Accounts.Contracts.Events;
using OweMe.Modules.Groups.Core.Repositories;
using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Groups.Core.Events.External;

internal class AccountProfileUpdatedHandler(
    IAccountRepository accountRepository,
    IGroupsUnitOfWork unitOfWork) : IIntegrationEventHandler<AccountProfileUpdated>
{
    private readonly IAccountRepository accountRepository = accountRepository;
    private readonly IGroupsUnitOfWork unitOfWork = unitOfWork;

    public async Task HandleAsync(AccountProfileUpdated message, CancellationToken ct)
    {
        var account = await accountRepository.GetAsync(message.Id, ct);
        if (account is null)
            return;

        account.Update(message.Email, message.DisplayName);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
