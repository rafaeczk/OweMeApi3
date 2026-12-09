using Microsoft.EntityFrameworkCore;
using OweMe.Modules.Friends.Contracts.Events;
using OweMe.Modules.Groups.Contracts.Events;
using OweMe.Modules.Groups.Core.Entities;
using OweMe.Modules.Groups.Core.Repositories;
using OweMe.Shared.Abstractions.Events;

namespace OweMe.Modules.Groups.Core.Events.External;

internal class FriendshipCreatedHandler(
    IGroupRepository groupRepository,
    IOutboxMessagesRepository outboxRepository,
    IGroupsUnitOfWork unitOfWork) : IIntegrationEventHandler<FriendshipCreated>
{
    private readonly IGroupRepository groupRepository = groupRepository;
    private readonly IOutboxMessagesRepository outboxRepository = outboxRepository;
    private readonly IGroupsUnitOfWork unitOfWork = unitOfWork;

    public async Task HandleAsync(FriendshipCreated message, CancellationToken ct)
    {
        var existing = await groupRepository.GetDirectBetweenUsersAsync(message.AccountAId, message.AccountBId, ct);
        if (existing is not null)
            return;

        var group = Group.CreateDirectWithUser(message.AccountAId, message.AccountBId, message.CreatedAt);

        await groupRepository.CreateAsync(group, ct);
        await outboxRepository.CreateAsync(new DirectGroupCreated(group.Id, message.AccountAId, message.AccountBId, group.CreatedAt));

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (await groupRepository.GetDirectBetweenUsersAsync(message.AccountAId, message.AccountBId, ct) is not null)
                return;

            throw;
        }
    }
}
