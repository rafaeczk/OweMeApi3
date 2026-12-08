using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Groups.Core.Entities;
using OweMe.Modules.Groups.Core.Repositories;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Groups.Core.DAL.Repositories;

internal class AccountRepository(GroupsDbContext context) : IAccountRepository
{
    private readonly GroupsDbContext context = context;

    public Task<Account?> GetAsync(AccountId id, CancellationToken ct = default)
        => context.Accounts.SingleOrDefaultAsync(a => a.Id == id, ct);

    public Task<List<Account>> GetByIdsAsync(IEnumerable<AccountId> ids, CancellationToken ct = default)
    {
        var idList = ids.Distinct().ToList();
        return context.Accounts.Where(a => idList.Contains(a.Id)).ToListAsync(ct);
    }

    public async Task CreateAsync(Account account, CancellationToken ct = default)
        => await context.Accounts.AddAsync(account, ct);
}
