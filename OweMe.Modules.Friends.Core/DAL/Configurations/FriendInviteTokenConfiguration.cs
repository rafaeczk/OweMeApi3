using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OweMe.Modules.Friends.Core.Entities;

namespace OweMe.Modules.Friends.Core.DAL.Configurations;

internal class FriendInviteTokenConfiguration : IEntityTypeConfiguration<FriendInviteToken>
{
    public void Configure(EntityTypeBuilder<FriendInviteToken> builder)
    {
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasConversion(x => x.Value, x => new(x));

        builder.Property(t => t.TokenHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.HasIndex(t => t.TokenHash).IsUnique();

        builder.Property(t => t.IssuerAccountId)
            .HasConversion(x => x.Value, x => new(x))
            .IsRequired();

        builder.HasIndex(t => t.IssuerAccountId);

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.ExpiresAt).IsRequired();
        builder.Property(t => t.UsedAt);

        builder.HasOne(t => t.IssuerAccount)
            .WithMany()
            .HasForeignKey(t => t.IssuerAccountId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
