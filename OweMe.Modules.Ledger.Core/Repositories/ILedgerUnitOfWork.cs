using Microsoft.EntityFrameworkCore.Storage;

namespace OweMe.Modules.Ledger.Core.Repositories;

internal interface ILedgerUnitOfWork
{
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
