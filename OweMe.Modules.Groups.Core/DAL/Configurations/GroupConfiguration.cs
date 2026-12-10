using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OweMe.Modules.Groups.Core.Entities;

namespace OweMe.Modules.Groups.Core.DAL.Configurations;

internal class GroupConfiguration : IEntityTypeConfiguration<Group>
{
    public void Configure(EntityTypeBuilder<Group> builder)
    {
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).HasConversion(x => x.Value, x => new(x));

        builder.Property(g => g.Type)
            .HasConversion(
                t => t.Value,
                s => new GroupType(s))
            .IsRequired()
            .HasMaxLength(16);

        builder.Property(g => g.Name).HasMaxLength(255);
        builder.Property(g => g.DirectPairKey).HasMaxLength(80);
        builder.HasIndex(g => g.DirectPairKey).IsUnique();
        builder.Property(g => g.CreatedAt).IsRequired();
        builder.Property(g => g.ArchivedAt);

        builder.HasMany(g => g.Members)
            .WithOne(m => m.Group)
            .HasForeignKey(m => m.GroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
