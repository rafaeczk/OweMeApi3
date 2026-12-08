using System.Linq.Expressions;
using OweMe.Modules.Friends.Core.DTOs;
using OweMe.Modules.Friends.Core.Entities;
using OweMe.Shared.Abstractions.Kernel.Ids;
using OweMe.Shared.Abstractions.Pagination;
using OweMe.Shared.Abstractions.Queries;

namespace OweMe.Modules.Friends.Core.Specifications;

internal class FriendsSpecification : BaseSpecification<Friendship>
{
    public FriendsSpecification(AccountId accountId, FriendsQueryDto query, PaginationParams pagination)
    {
        AddCriteria(f => f.AccountAId == accountId || f.AccountBId == accountId);

        AddInclude(f => f.AccountA);
        AddInclude(f => f.AccountB);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            AddCriteria(f => f.AccountAId == accountId
                ? f.AccountB.Email.ToLower().Contains(term) || f.AccountB.DisplayName.ToLower().Contains(term)
                : f.AccountA.Email.ToLower().Contains(term) || f.AccountA.DisplayName.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Email))
        {
            var email = query.Email.Trim().ToLower();
            AddCriteria(f => f.AccountAId == accountId
                ? f.AccountB.Email.ToLower().Contains(email)
                : f.AccountA.Email.ToLower().Contains(email));
        }

        if (!string.IsNullOrWhiteSpace(query.DisplayName))
        {
            var displayName = query.DisplayName.Trim().ToLower();
            AddCriteria(f => f.AccountAId == accountId
                ? f.AccountB.DisplayName.ToLower().Contains(displayName)
                : f.AccountA.DisplayName.ToLower().Contains(displayName));
        }

        Expression<Func<Friendship, object>> orderByExpression = query.SortBy.Value switch
        {
            FriendSortBy.Email => f => f.AccountAId == accountId ? f.AccountB.Email : f.AccountA.Email,
            FriendSortBy.FriendsSince => f => f.CreatedAt,
            _ => f => f.AccountAId == accountId ? f.AccountB.DisplayName : f.AccountA.DisplayName
        };

        if (query.SortDirection.Value == SortDirection.Desc)
            ApplyOrderByDescending(orderByExpression);
        else
            ApplyOrderBy(orderByExpression);

        ApplyPaging(pagination);
    }
}
