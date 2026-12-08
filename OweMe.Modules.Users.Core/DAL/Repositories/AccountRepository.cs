using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Accounts.Core.Entities;
using OweMe.Modules.Accounts.Core.Repositories;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Accounts.Core.DAL.Repositories;

internal class AccountRepository(AccountDbContext context) : IAccountRepository
{
    private readonly AccountDbContext context = context;

    public async Task CreateAsync(Account account)
    {
        await context.Accounts.AddAsync(account);
    }

    public async Task DeleteAsync(Account account)
    {
        context.Accounts.Remove(account);
    }

    public async Task<Account?> GetAsync(AccountId id)
    {
        return await context.Accounts.SingleOrDefaultAsync(a => a.Id == id);
    }

    public async Task<Account?> GetAsync(string email)
    {
        return await context.Accounts.SingleOrDefaultAsync(a => a.Email == email);
    }

    public async Task<IReadOnlyList<Account>> GetAllAsync()
    {
        return await context.Accounts
            .OrderBy(a => a.Email)
            .ToListAsync();
    }

    public async Task UpdateAsync(Account account)
    {
        context.Accounts.Update(account);
    }
}
