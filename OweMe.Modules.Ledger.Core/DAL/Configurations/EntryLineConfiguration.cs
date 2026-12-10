using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OweMe.Modules.Ledger.Core.Entities;

namespace OweMe.Modules.Ledger.Core.DAL.Configurations;

internal class EntryLineConfiguration : IEntityTypeConfiguration<EntryLine>
{
    public void Configure(EntityTypeBuilder<EntryLine> builder)
    {
        builder.HasKey(l => new { l.RevisionId, l.MemberId });

        builder.Property(l => l.RevisionId).HasConversion(x => x.Value, x => new(x));
        builder.Property(l => l.MemberId).HasConversion(x => x.Value, x => new(x));

        builder.Property(l => l.OriginalAmount).IsRequired();
        builder.Property(l => l.AmountPln).IsRequired();

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_EntryLines_OriginalAmount_Positive", "\"OriginalAmount\" > 0");
            t.HasCheckConstraint("CK_EntryLines_AmountPln_Positive", "\"AmountPln\" > 0");
        });
    }
}
