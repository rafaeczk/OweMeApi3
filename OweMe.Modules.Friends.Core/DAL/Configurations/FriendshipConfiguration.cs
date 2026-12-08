using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OweMe.Modules.Friends.Core.Entities;

namespace OweMe.Modules.Friends.Core.DAL.Configurations;

internal class FriendshipConfiguration : IEntityTypeConfiguration<Friendship>
{
    public void Configure(EntityTypeBuilder<Friendship> builder)
    {
        builder.HasKey(f => new { f.AccountAId, f.AccountBId });

        builder.Property(f => f.AccountAId).HasConversion(x => x.Value, x => new(x));
        builder.Property(f => f.AccountBId).HasConversion(x => x.Value, x => new(x));

        builder.HasIndex(f => f.DirectGroupId).IsUnique();

        builder.Property(f => f.CreatedAt).IsRequired();

        builder.HasOne(f => f.AccountA)
            .WithMany()
            .HasForeignKey(f => f.AccountAId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.AccountB)
            .WithMany()
            .HasForeignKey(f => f.AccountBId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
