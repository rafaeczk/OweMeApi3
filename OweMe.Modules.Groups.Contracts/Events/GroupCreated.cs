using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Groups.Contracts.Events;

public record GroupCreated(Guid GroupId, string Type, string? Name, Guid CreatedBy, DateTime CreatedAt) : IIntegrationEvent;
