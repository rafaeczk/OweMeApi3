using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Groups.Contracts.Events;

public record GroupMemberAdded(Guid GroupId, Guid MemberId, Guid? AccountId, string? GhostName, Guid AddedBy, DateTime AddedAt) : IIntegrationEvent;
