using OweMe.Modules.Friends.Core.Entities;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Friends.Core.Repositories;

internal interface IAccountRepository
{
    Task<Account?> GetAsync(AccountId id, CancellationToken ct = default);
    Task<Account?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task CreateAsync(Account account, CancellationToken ct = default);
}
