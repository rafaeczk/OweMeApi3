using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Accounts.Core.Entities;

internal class Account
{
    public AccountId Id { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string Hash { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private Account() { }
    public static Account Create(string email, string hash, string displayName, DateTime createdAt)
    {
        return new Account
        {
            Id = Guid.NewGuid(),
            Email = email,
            Hash = hash,
            DisplayName = displayName,
            CreatedAt = createdAt
        };
    }

    public static Account Create(Guid id, string email, string hash, string displayName, DateTime createdAt)
    {
        return new Account
        {
            Id = id,
            Email = email,
            Hash = hash,
            DisplayName = displayName,
            CreatedAt = createdAt
        };
    }

    public void UpdateProfile(string email, string displayName)
    {
        Email = email;
        DisplayName = displayName;
    }

    public void ChangePassword(string hash)
    {
        Hash = hash;
    }
}
