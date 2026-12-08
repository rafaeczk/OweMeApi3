namespace OweMe.Modules.Accounts.Core.DTOs;

public record AccountDto(Guid Id, string Email, string DisplayName, DateTime CreatedAt);
