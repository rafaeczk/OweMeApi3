using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OweMe.Modules.Ledger.Core.Entities;

namespace OweMe.Modules.Ledger.Core.DAL.Configurations;

internal class EntryRevisionConfiguration : IEntityTypeConfiguration<EntryRevision>
{
    public void Configure(EntityTypeBuilder<EntryRevision> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.EntryId).IsRequired();
        builder.Property(r => r.Version).IsRequired();
        builder.Property(r => r.PayerMemberId).IsRequired();
        builder.Property(r => r.Title).IsRequired().HasMaxLength(255);
        builder.Property(r => r.Currency).IsRequired().IsFixedLength().HasMaxLength(3);
        builder.Property(r => r.Archived).IsRequired().HasDefaultValue(false);

        builder.Property(r => r.AuthorAccountId)
            .HasConversion(x => x.Value, x => new(x))
            .IsRequired();

        builder.Property(r => r.CreatedAt).IsRequired();

        builder.HasIndex(r => new { r.EntryId, r.Version })
            .IsUnique();

        builder.HasMany(r => r.Lines)
            .WithOne(l => l.Revision)
            .HasForeignKey(l => l.RevisionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
