using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OweMe.Modules.Accounts.Core.DTOs;
using OweMe.Modules.Accounts.Core.Services;
using OweMe.Shared.Abstractions.Contexts;
using OweMe.Shared.Abstractions.Messages;
using OweMe.Shared.Infrastructure.Api;
using OweMe.Shared.Infrastructure.Auth;

namespace OweMe.Modules.Accounts.Api.Controllers;

internal class AccountController(IIdentityService identityService, IContext context, AuthOptions authOptions, IMessageDispatcher messageDispatcher) : BaseController
{
    private readonly IIdentityService identityService = identityService;
    private readonly IContext context = context;
    private readonly IMessageDispatcher messageDispatcher = messageDispatcher;

    [HttpPost("sign-up")]
    public async Task<ActionResult> SignUp([FromBody] CreateAccountDto dto)
    {
        await identityService.CreateAccountAsync(new(Guid.NewGuid(), dto.Email, dto.DisplayName, dto.Password));
        return NoContent();
    }

    [HttpPost("sign-in")]
    public async Task<ActionResult<SignInResponseDto>> SignIn([FromBody] SignInDto dto)
    {
        var jwt = await identityService.SignInAsync(new(dto.Email, dto.Password));

        var cookieOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = DateTimeOffset.FromUnixTimeMilliseconds(jwt.Expires)
        };

        Response.Cookies.Append(authOptions.Challenge, jwt.AccessToken, cookieOptions);

        var response = new SignInResponseDto(
            jwt.AccessToken,
            new SignInUserDto(Guid.Parse(jwt.Id), jwt.Email, jwt.DisplayName, jwt.CreatedAt));

        return Ok(response);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AccountDto>> GetMe()
    {
        return this.OkOrNotFound(await identityService.GetAsync(context.Identity.Id));
    }

    [HttpPut("me")]
    [Authorize]
    public async Task<ActionResult<AccountDto>> UpdateMe([FromBody] UpdateProfileDto dto)
    {
        var result = await identityService.UpdateProfileAsync(
            context.Identity.Id,
            new UpdateProfileCommand(dto.Email, dto.DisplayName));

        return Ok(result);
    }

    [HttpPut("me/password")]
    [Authorize]
    public async Task<ActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        await identityService.ChangePasswordAsync(
            context.Identity.Id,
            new ChangePasswordCommand(dto.CurrentPassword, dto.NewPassword));

        return Ok();
    }
}
