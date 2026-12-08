using MediatR;
using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Friends.Core.Repositories;

internal interface IOutboxMessagesRepository : IModuleOutboxRepository
{
    Task CreateAsync<Event>(Event @event) where Event : INotification;
}
