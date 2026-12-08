using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Friends.Core.Entities;

internal class Account
{
    public AccountId Id { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;

    private Account() { }

    public static Account Create(Guid id, string email, string displayName)
    {
        return new Account
        {
            Id = id,
            Email = email.ToLowerInvariant(),
            DisplayName = displayName
        };
    }

    public void Update(string email, string displayName)
    {
        Email = email.ToLowerInvariant();
        DisplayName = displayName;
    }
}
