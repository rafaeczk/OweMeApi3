using OweMe.Modules.Accounts.Core.DTOs;
using OweMe.Shared.Abstractions.Auth;
using OweMe.Shared.Abstractions.Kernel.Ids;

namespace OweMe.Modules.Accounts.Core.Services;

public interface IIdentityService
{
    Task<AccountDto?> GetAsync(AccountId id);
    Task<IReadOnlyList<AccountDto>> GetAllAsync();
    Task<JsonWebToken> SignInAsync(SignInCommand dto);
    Task CreateAccountAsync(CreateAccountCommand dto);
    Task DeleteAccountAsync(AccountId id);
    Task<AccountDto?> UpdateProfileAsync(AccountId id, UpdateProfileCommand dto);
    Task ChangePasswordAsync(AccountId id, ChangePasswordCommand dto);
}

public record SignInCommand(string Email, string Password);

public record CreateAccountCommand(AccountId Id, string Email, string DisplayName, string Password);

public record UpdateProfileCommand(string Email, string DisplayName);

public record ChangePasswordCommand(string CurrentPassword, string NewPassword);
