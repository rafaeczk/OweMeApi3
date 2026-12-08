using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OweMe.Modules.Accounts.Core.Entities;

namespace OweMe.Modules.Accounts.Core.DAL.Configurations;

internal class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasConversion(x => x.Value, x => new(x));

        builder.HasIndex(a => a.Email).IsUnique();
        builder.Property(a => a.Email).IsRequired();

        builder.Property(a => a.Hash).IsRequired();

        builder.Property(a => a.DisplayName).IsRequired().HasMaxLength(255);

        builder.Property(a => a.CreatedAt).IsRequired();
    }
}
