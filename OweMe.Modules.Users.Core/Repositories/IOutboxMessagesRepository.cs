using OweMe.Shared.Abstractions.Events;
using MediatR;

namespace OweMe.Modules.Accounts.Core.Repositories;

internal interface IOutboxMessagesRepository : IModuleOutboxRepository
{
    Task CreateAsync<Event>(Event @event)
        where Event : INotification;
}
