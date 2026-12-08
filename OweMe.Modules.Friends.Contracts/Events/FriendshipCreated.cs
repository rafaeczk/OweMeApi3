using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Friends.Contracts.Events;

public record FriendshipCreated(Guid AccountAId, Guid AccountBId, DateTime CreatedAt) : IIntegrationEvent;
