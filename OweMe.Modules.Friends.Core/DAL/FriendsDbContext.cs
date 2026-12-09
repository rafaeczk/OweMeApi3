using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Friends.Core.Entities;

namespace OweMe.Modules.Friends.Core.DAL;

internal class FriendsDbContext(DbContextOptions<FriendsDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts { get; set; }
    public DbSet<Friendship> Friendships { get; set; }
    public DbSet<FriendInviteToken> FriendInviteTokens { get; set; }
    public DbSet<OutboxMessage> OutboxMessages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("friends");
        modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
    }
}
