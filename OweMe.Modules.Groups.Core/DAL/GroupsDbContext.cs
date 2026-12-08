using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Groups.Core.Entities;

namespace OweMe.Modules.Groups.Core.DAL;

internal class GroupsDbContext(DbContextOptions<GroupsDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts { get; set; }
    public DbSet<Group> Groups { get; set; }
    public DbSet<GroupMember> GroupMembers { get; set; }
    public DbSet<OutboxMessage> OutboxMessages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("groups");
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
    }
}
