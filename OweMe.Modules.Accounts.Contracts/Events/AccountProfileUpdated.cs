using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Accounts.Contracts.Events;

public record AccountProfileUpdated(Guid Id, string Email, string DisplayName) : IIntegrationEvent;
