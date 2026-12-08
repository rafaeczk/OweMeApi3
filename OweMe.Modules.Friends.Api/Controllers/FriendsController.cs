using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OweMe.Modules.Friends.Core.DTOs;
using OweMe.Modules.Friends.Core.Services;
using OweMe.Shared.Abstractions.Contexts;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Friends.Api.Controllers;

[Authorize]
internal class FriendsController(IFriendsService friendsService, IContext context) : BaseController
{
    private readonly IFriendsService friendsService = friendsService;
    private readonly IContext context = context;

    [HttpGet]
    public async Task<ActionResult<PagedResult<FriendDto>>> GetFriends([FromQuery] FriendsQueryDto query, CancellationToken ct)
    {
        var result = await friendsService.GetFriendsAsync(context.Identity.Id, query, ct);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<FriendDto>> AddFriend([FromBody] AddFriendDto dto, CancellationToken ct)
    {
        var result = await friendsService.AddFriendByEmailAsync(context.Identity.Id, dto.Email, ct);
        return Ok(result);
    }
}
