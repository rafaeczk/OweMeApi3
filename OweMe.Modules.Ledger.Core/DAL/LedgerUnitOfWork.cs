using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using OweMe.Modules.Ledger.Core.Repositories;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Ledger.Core.DAL;

internal class LedgerUnitOfWork(LedgerDbContext context) : ILedgerUnitOfWork
{
    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default)
        => context.Database.BeginTransactionAsync(ct);

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsRevisionVersionUniqueViolation(ex))
        {
            throw new ConcurrencyException();
        }
    }

    private static bool IsRevisionVersionUniqueViolation(DbUpdateException ex)
    {
        if (ex.InnerException is PostgresException { SqlState: "23505" } pgEx)
        {
            return pgEx.ConstraintName is not null &&
                   pgEx.ConstraintName.Contains("EntryRevisions", StringComparison.OrdinalIgnoreCase);
        }

        var message = ex.InnerException?.Message;
        return message is not null &&
               message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase) &&
               message.Contains("EntryId", StringComparison.OrdinalIgnoreCase) &&
               message.Contains("Version", StringComparison.OrdinalIgnoreCase);
    }
}
