using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Friends.Core.Entities;
using OweMe.Modules.Friends.Core.Repositories;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Friends.Core.DAL.Repositories;

internal class AccountRepository(FriendsDbContext context) : IAccountRepository
{
    private readonly FriendsDbContext context = context;

    public Task<Account?> GetAsync(AccountId id, CancellationToken ct = default)
        => context.Accounts.SingleOrDefaultAsync(a => a.Id == id, ct);

    public Task<Account?> GetByEmailAsync(string email, CancellationToken ct = default)
        => context.Accounts.SingleOrDefaultAsync(a => a.Email == email, ct);

    public async Task CreateAsync(Account account, CancellationToken ct = default)
        => await context.Accounts.AddAsync(account, ct);
}
