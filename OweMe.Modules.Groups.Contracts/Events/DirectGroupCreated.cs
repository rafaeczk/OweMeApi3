using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Groups.Contracts.Events;

public record DirectGroupCreated(Guid GroupId, Guid AccountAId, Guid AccountBId, DateTime CreatedAt) : IIntegrationEvent;
