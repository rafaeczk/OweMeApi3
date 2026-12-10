using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OweMe.Modules.Ledger.Core.DTOs;
using OweMe.Modules.Ledger.Core.Services;
using OweMe.Shared.Abstractions.Contexts;
using OweMe.Shared.Abstractions.Pagination;

namespace OweMe.Modules.Ledger.Api.Controllers;

[Authorize]
internal class LedgerController(ILedgerService ledgerService, IContext context) : BaseController
{
    private readonly ILedgerService ledgerService = ledgerService;
    private readonly IContext context = context;

    [HttpPost("groups/{groupId:guid}/entries")]
    public async Task<ActionResult<EntryDetailsDto>> CreateEntry(
        Guid groupId,
        [FromBody] CreateEntryDto dto,
        CancellationToken ct)
    {
        var result = await ledgerService.CreateEntryAsync(context.Identity.Id, groupId, dto, ct);
        return CreatedAtAction(nameof(GetEntry), new { entryId = result.Id }, result);
    }

    [HttpPost("entries/{entryId:guid}/revisions")]
    public async Task<ActionResult<EntryDetailsDto>> ReviseEntry(
        Guid entryId,
        [FromBody] ReviseEntryDto dto,
        CancellationToken ct)
    {
        var result = await ledgerService.ReviseEntryAsync(context.Identity.Id, entryId, dto, ct);
        return Ok(result);
    }

    [HttpPost("entries/{entryId:guid}/archive")]
    public async Task<ActionResult<EntryDetailsDto>> ArchiveEntry(
        Guid entryId,
        [FromBody] ArchiveEntryDto dto,
        CancellationToken ct)
    {
        var result = await ledgerService.ArchiveEntryAsync(context.Identity.Id, entryId, dto, ct);
        return Ok(result);
    }

    [HttpGet("groups/{groupId:guid}/timeline")]
    public async Task<ActionResult<PagedResult<TimelineItemDto>>> GetTimeline(
        Guid groupId,
        [FromQuery] TimelineQueryDto query,
        CancellationToken ct)
    {
        var result = await ledgerService.GetTimelineAsync(context.Identity.Id, groupId, query, ct);
        return Ok(result);
    }

    [HttpGet("entries/{entryId:guid}")]
    public async Task<ActionResult<EntryDetailsDto>> GetEntry(Guid entryId, CancellationToken ct)
    {
        var result = await ledgerService.GetEntryAsync(context.Identity.Id, entryId, ct);
        return Ok(result);
    }

    [HttpGet("groups/{groupId:guid}/summary")]
    public async Task<ActionResult<GroupSummaryDto>> GetGroupSummary(Guid groupId, CancellationToken ct)
    {
        var result = await ledgerService.GetGroupSummaryAsync(context.Identity.Id, groupId, ct);
        return Ok(result);
    }
}
