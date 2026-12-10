using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OweMe.Modules.Groups.Core.Entities;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Groups.Core.DAL.Configurations;

internal class GroupMemberConfiguration : IEntityTypeConfiguration<GroupMember>
{
    public void Configure(EntityTypeBuilder<GroupMember> builder)
    {
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasConversion(x => x.Value, x => new(x));

        builder.Property(m => m.GroupId)
            .HasConversion(x => x.Value, x => new(x))
            .IsRequired();

        builder.Property(m => m.AccountId)
            .HasConversion(
                x => x == null! ? (Guid?)null : x.Value,
                x => x == null ? null : new AccountId(x.Value));

        builder.Property(m => m.GhostName).HasMaxLength(255);

        builder.Property(m => m.AddedBy)
            .HasConversion(x => x.Value, x => new(x))
            .IsRequired();

        builder.Property(m => m.AddedAt).IsRequired();

        builder.HasIndex(m => new { m.GroupId, m.AccountId })
            .IsUnique()
            .HasFilter("\"AccountId\" IS NOT NULL");

        builder.HasOne(m => m.Account)
            .WithMany()
            .HasForeignKey(m => m.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.AddedByAccount)
            .WithMany()
            .HasForeignKey(m => m.AddedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
