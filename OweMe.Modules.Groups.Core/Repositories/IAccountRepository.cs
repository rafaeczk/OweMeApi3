using OweMe.Modules.Groups.Core.Entities;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Groups.Core.Repositories;

internal interface IAccountRepository
{
    Task<Account?> GetAsync(AccountId id, CancellationToken ct = default);
    Task<List<Account>> GetByIdsAsync(IEnumerable<AccountId> ids, CancellationToken ct = default);
    Task CreateAsync(Account account, CancellationToken ct = default);
}
