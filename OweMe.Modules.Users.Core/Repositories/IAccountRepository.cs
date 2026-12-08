using OweMe.Modules.Accounts.Core.Entities;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Accounts.Core.Repositories;

internal interface IAccountRepository
{
    Task<Account?> GetAsync(AccountId id);
    Task<Account?> GetAsync(string email);
    Task<IReadOnlyList<Account>> GetAllAsync();
    Task CreateAsync(Account account);
    Task UpdateAsync(Account account);
    Task DeleteAsync(Account account);
}
