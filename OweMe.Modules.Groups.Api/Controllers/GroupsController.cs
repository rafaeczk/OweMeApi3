using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OweMe.Modules.Groups.Core.DTOs;
using OweMe.Modules.Groups.Core.Services;
using OweMe.Shared.Abstractions.Contexts;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Groups.Api.Controllers;

[Authorize]
internal class GroupsController(IGroupsService groupsService, IContext context) : BaseController
{
    private readonly IGroupsService groupsService = groupsService;
    private readonly IContext context = context;

    [HttpGet]
    public async Task<ActionResult<PagedResult<GroupDto>>> GetMyGroups([FromQuery] GroupsQueryDto query, CancellationToken ct)
    {
        var result = await groupsService.GetMyGroupsAsync(context.Identity.Id, query, ct);
        return Ok(result);
    }

    [HttpGet("{groupId:guid}")]
    public async Task<ActionResult<GroupDto>> GetGroup(Guid groupId, CancellationToken ct)
    {
        var result = await groupsService.GetGroupAsync(context.Identity.Id, groupId, ct);
        return Ok(result);
    }

    [HttpGet("direct/user/{accountId:guid}")]
    public async Task<ActionResult<GroupDto>> GetDirectWithUser(Guid accountId, CancellationToken ct)
    {
        var result = await groupsService.GetDirectWithUserAsync(context.Identity.Id, accountId, ct);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<GroupDto>> CreateGroup([FromBody] CreateGroupDto dto, CancellationToken ct)
    {
        var result = await groupsService.CreateGroupAsync(context.Identity.Id, dto, ct);
        return CreatedAtAction(nameof(GetGroup), new { groupId = result.Id }, result);
    }

    [HttpPost("direct/ghost")]
    public async Task<ActionResult<GroupDto>> CreateDirectWithGhost([FromBody] CreateDirectGhostGroupDto dto, CancellationToken ct)
    {
        var result = await groupsService.CreateDirectWithGhostAsync(context.Identity.Id, dto, ct);
        return CreatedAtAction(nameof(GetGroup), new { groupId = result.Id }, result);
    }

    [HttpPost("{groupId:guid}/members/users")]
    public async Task<ActionResult<GroupMemberDto>> AddUserMember(Guid groupId, [FromBody] AddUserMemberDto dto, CancellationToken ct)
    {
        var result = await groupsService.AddUserMemberAsync(context.Identity.Id, groupId, dto, ct);
        return Ok(result);
    }

    [HttpPost("{groupId:guid}/members/ghosts")]
    public async Task<ActionResult<GroupMemberDto>> AddGhostMember(Guid groupId, [FromBody] AddGhostMemberDto dto, CancellationToken ct)
    {
        var result = await groupsService.AddGhostMemberAsync(context.Identity.Id, groupId, dto, ct);
        return Ok(result);
    }

    [HttpDelete("{groupId:guid}/members/{memberId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid groupId, Guid memberId, CancellationToken ct)
    {
        await groupsService.RemoveMemberAsync(context.Identity.Id, groupId, memberId, ct);
        return NoContent();
    }

    [HttpPatch("{groupId:guid}/name")]
    public async Task<IActionResult> RenameGroup(Guid groupId, [FromBody] RenameGroupDto dto, CancellationToken ct)
    {
        await groupsService.RenameGroupAsync(context.Identity.Id, groupId, dto, ct);
        return NoContent();
    }

    [HttpPost("{groupId:guid}/archive")]
    public async Task<IActionResult> ArchiveGroup(Guid groupId, CancellationToken ct)
    {
        await groupsService.ArchiveGroupAsync(context.Identity.Id, groupId, ct);
        return NoContent();
    }
}
