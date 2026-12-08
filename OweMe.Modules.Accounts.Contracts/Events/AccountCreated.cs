using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Accounts.Contracts.Events;

public record AccountCreated(Guid Id, string Email, string DisplayName) : IIntegrationEvent;
