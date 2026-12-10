using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OweMe.Modules.Ledger.Core.Entities;

namespace OweMe.Modules.Ledger.Core.DAL.Configurations;

internal class EntryConfiguration : IEntityTypeConfiguration<Entry>
{
    public void Configure(EntityTypeBuilder<Entry> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasConversion(x => x.Value, x => new(x));

        builder.Ignore(e => e.Version);
        builder.Ignore(e => e.Events);

        builder.Property(e => e.GroupId)
            .HasConversion(x => x.Value, x => new(x))
            .IsRequired();

        builder.Property(e => e.Type)
            .HasConversion(
                t => t.Value,
                s => new EntryType(s))
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(e => e.IdempotencyKey)
            .IsRequired()
            .HasMaxLength(255);

        builder.HasIndex(e => new { e.GroupId, e.IdempotencyKey })
            .IsUnique();

        builder.HasMany(e => e.Revisions)
            .WithOne(r => r.Entry)
            .HasForeignKey(r => r.EntryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
