using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Ledger.Core.Entities;

namespace OweMe.Modules.Ledger.Core.DAL;

internal class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options)
{
    public DbSet<Entry> Entries { get; set; }
    public DbSet<EntryRevision> EntryRevisions { get; set; }
    public DbSet<EntryLine> EntryLines { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("ledger");
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
    }
}
