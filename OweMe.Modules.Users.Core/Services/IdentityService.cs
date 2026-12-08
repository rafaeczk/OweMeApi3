using Microsoft.AspNetCore.Identity;
using OweMe.Modules.Accounts.Contracts.Events;
using OweMe.Modules.Accounts.Core.DTOs;
using OweMe.Modules.Accounts.Core.Entities;
using OweMe.Modules.Accounts.Core.Exceptions;
using OweMe.Modules.Accounts.Core.Repositories;
using OweMe.Shared.Abstractions.Auth;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Time;

namespace OweMe.Modules.Accounts.Core.Services;

internal class IdentityService(
    IAccountRepository accountRepository,
    IOutboxMessagesRepository outboxRepository,
    IAccountUnitOfWork unitOfWork,
    IPasswordHasher<Account> passwordHasher,
    IAuthManager authManager,
    IClock clock) : IIdentityService
{
    private readonly IAccountRepository accountRepository = accountRepository;
    private readonly IOutboxMessagesRepository outboxRepository = outboxRepository;
    private readonly IAccountUnitOfWork unitOfWork = unitOfWork;
    private readonly IPasswordHasher<Account> passwordHasher = passwordHasher;
    private readonly IAuthManager authManager = authManager;
    private readonly IClock clock = clock;

    public async Task<AccountDto?> GetAsync(AccountId id)
    {
        var account = await accountRepository.GetAsync(id);

        if (account is null)
            return null;

        return new(account.Id, account.Email, account.DisplayName, account.CreatedAt);
    }

    public async Task<IReadOnlyList<AccountDto>> GetAllAsync()
    {
        var accounts = await accountRepository.GetAllAsync();
        return [.. accounts.Select(a => new AccountDto(a.Id, a.Email, a.DisplayName, a.CreatedAt))];
    }

    public async Task<JsonWebToken> SignInAsync(SignInCommand command)
    {
        var email = command.Email.ToLowerInvariant();
        var account = await accountRepository.GetAsync(email);

        if (account is null)
            throw new InvalidCredentialsException();

        if (passwordHasher.VerifyHashedPassword(default!, account.Hash, command.Password) == PasswordVerificationResult.Failed)
            throw new InvalidCredentialsException();

        var jwt = authManager.CreateToken(account.Id.Value.ToString());
        jwt.Email = account.Email;
        jwt.DisplayName = account.DisplayName;
        jwt.CreatedAt = account.CreatedAt;

        return jwt;
    }

    public async Task CreateAccountAsync(CreateAccountCommand command)
    {
        var email = command.Email.ToLowerInvariant();

        var foundAccount = await accountRepository.GetAsync(email);

        if (foundAccount is not null)
            throw new EmailInUseException();

        var hash = passwordHasher.HashPassword(default!, command.Password);

        var account = Account.Create(command.Id, email, hash, command.DisplayName, clock.UtcNow());

        await accountRepository.CreateAsync(account);
        await outboxRepository.CreateAsync(new AccountCreated(account.Id, account.Email, account.DisplayName));

        await unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAccountAsync(AccountId id)
    {
        var account = await accountRepository.GetAsync(id);

        if (account is null)
            throw new AccountNotFoundException();

        await accountRepository.DeleteAsync(account);
        await unitOfWork.SaveChangesAsync();
    }

    public async Task<AccountDto?> UpdateProfileAsync(AccountId id, UpdateProfileCommand command)
    {
        var account = await accountRepository.GetAsync(id);

        if (account is null)
            throw new AccountNotFoundException();

        var email = command.Email.ToLowerInvariant();

        if (email != account.Email)
        {
            var existing = await accountRepository.GetAsync(email);
            if (existing is not null)
                throw new EmailInUseException();
        }

        account.UpdateProfile(email, command.DisplayName);
        await outboxRepository.CreateAsync(new AccountProfileUpdated(account.Id, account.Email, account.DisplayName));

        try
        {
            await unitOfWork.SaveChangesAsync();
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            throw new EmailInUseException();
        }

        return new AccountDto(account.Id, account.Email, account.DisplayName, account.CreatedAt);
    }

    public async Task ChangePasswordAsync(AccountId id, ChangePasswordCommand command)
    {
        if (command.NewPassword.Length < 6)
            throw new InvalidPasswordException("Password must be at least 6 characters");

        if (command.CurrentPassword == command.NewPassword)
            throw new InvalidPasswordException("New password must be different from current password");

        var account = await accountRepository.GetAsync(id);

        if (account is null)
            throw new AccountNotFoundException();

        if (passwordHasher.VerifyHashedPassword(default!, account.Hash, command.CurrentPassword) == PasswordVerificationResult.Failed)
            throw new InvalidCredentialsException();

        var hash = passwordHasher.HashPassword(default!, command.NewPassword);
        account.ChangePassword(hash);

        try
        {
            await unitOfWork.SaveChangesAsync();
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            throw new InvalidPasswordException("Failed to update password");
        }
    }
}
