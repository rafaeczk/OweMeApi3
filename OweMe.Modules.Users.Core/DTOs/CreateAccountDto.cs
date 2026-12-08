using System.ComponentModel.DataAnnotations;

namespace OweMe.Modules.Accounts.Core.DTOs;

public record CreateAccountDto(
    [Required] string Email,
    [Required, MaxLength(255)] string DisplayName,
    [Required, MinLength(6)] string Password);
