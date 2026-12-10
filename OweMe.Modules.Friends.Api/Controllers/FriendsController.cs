using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OweMe.Modules.Friends.Core.Commands;
using OweMe.Modules.Friends.Core.DTOs;
using OweMe.Modules.Friends.Core.Queries;
using OweMe.Shared.Abstractions.Api;
using OweMe.Shared.Abstractions.Contexts;
using OweMe.Shared.Abstractions.Messages;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Friends.Api.Controllers;

[Authorize]
internal class FriendsController(IMessageDispatcher messageDispatcher, IContext context) : BaseController
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<FriendDto>>> GetFriends([FromQuery] FriendsQueryDto query, CancellationToken ct)
    {
        var result = await messageDispatcher.Send(new GetFriendsQuery(context.Identity.Id, query), ct);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<FriendDto>> AddFriend([FromBody] AddFriendDto dto, CancellationToken ct)
    {
        var result = await messageDispatcher.Send(new AddFriendByEmailCommand(context.Identity.Id, dto.Email), ct);
        return Ok(result);
    }

    [HttpPost("qr-tokens")]
    [EnableRateLimiting(RateLimitPolicies.QrTokenGenerate)]
    public async Task<ActionResult<QrTokenDto>> GenerateQrToken(CancellationToken ct)
    {
        var result = await messageDispatcher.Send(new GenerateQrTokenCommand(context.Identity.Id), ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("qr-tokens/redeem")]
    [EnableRateLimiting(RateLimitPolicies.QrTokenRedeem)]
    public async Task<ActionResult<QrFriendDto>> RedeemQrToken([FromBody] RedeemQrTokenDto dto, CancellationToken ct)
    {
        var result = await messageDispatcher.Send(new RedeemQrTokenCommand(context.Identity.Id, dto.Token), ct);
        return Ok(result);
    }
}
