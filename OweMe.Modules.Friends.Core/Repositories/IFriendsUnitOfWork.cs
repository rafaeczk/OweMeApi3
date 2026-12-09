using Microsoft.EntityFrameworkCore.Storage;
using OweMe.Shared.Abstractions.Kernel;

namespace OweMe.Modules.Friends.Core.Repositories;

internal interface IFriendsUnitOfWork : IUnitOfWork
{
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default);
}
