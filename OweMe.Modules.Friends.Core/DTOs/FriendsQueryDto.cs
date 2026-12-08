using OweMe.Shared.Abstractions.Queries;

namespace OweMe.Modules.Friends.Core.DTOs;

internal class FriendsQueryDto
{
    public string? Search { get; set; }
    public string? Email { get; set; }
    public string? DisplayName { get; set; }
    public FriendSortBy SortBy { get; set; } = new(FriendSortBy.DisplayName);
    public SortDirection SortDirection { get; set; } = new(SortDirection.Asc);
    public int? PageNumber { get; set; }
    public int? PageSize { get; set; }
}
