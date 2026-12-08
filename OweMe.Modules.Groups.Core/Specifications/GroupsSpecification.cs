using System.Linq.Expressions;
using OweMe.Modules.Groups.Core.DTOs;
using OweMe.Modules.Groups.Core.Entities;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;
using OweMe.Shared.Abstractions.Queries;

namespace OweMe.Modules.Groups.Core.Specifications;

internal class GroupsSpecification : BaseSpecification<Group>
{
    public GroupsSpecification(AccountId accountId, GroupsQueryDto query, PaginationParams pagination)
    {
        AddCriteria(g => g.Members.Any(m => m.AccountId == accountId));

        if (query.Type is not null)
            AddCriteria(g => g.Type == query.Type);

        if (!query.IncludeArchived)
            AddCriteria(g => g.ArchivedAt == null);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            AddCriteria(g =>
                (g.Name != null && g.Name.ToLower().Contains(term)) ||
                g.Members.Any(m =>
                    (m.GhostName != null && m.GhostName.ToLower().Contains(term)) ||
                    (m.Account != null && (m.Account.DisplayName.ToLower().Contains(term) || m.Account.Email.ToLower().Contains(term)))));
        }

        Expression<Func<Group, object>> orderByExpression = query.SortBy.Value switch
        {
            GroupSortBy.Name => g => g.Name ?? string.Empty,
            _ => g => g.CreatedAt
        };

        if (query.SortDirection.Value == SortDirection.Desc)
            ApplyOrderByDescending(orderByExpression);
        else
            ApplyOrderBy(orderByExpression);

        ApplyPaging(pagination);
    }
}
