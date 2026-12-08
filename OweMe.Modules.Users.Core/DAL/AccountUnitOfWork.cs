using OweMe.Modules.Accounts.Core.Repositories;

namespace OweMe.Modules.Accounts.Core.DAL;

internal class AccountUnitOfWork(AccountDbContext context) : IAccountUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        return context.SaveChangesAsync(ct);
    }
}
