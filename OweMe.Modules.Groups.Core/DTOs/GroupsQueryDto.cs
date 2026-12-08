using OweMe.Modules.Groups.Core.Entities;
using OweMe.Shared.Abstractions.Queries;

namespace OweMe.Modules.Groups.Core.DTOs;

internal class GroupsQueryDto
{
    public string? Search { get; set; }
    public GroupType? Type { get; set; }
    public bool IncludeArchived { get; set; } = false;
    public GroupSortBy SortBy { get; set; } = new(GroupSortBy.CreatedAt);
    public SortDirection SortDirection { get; set; } = new(SortDirection.Desc);
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
}
