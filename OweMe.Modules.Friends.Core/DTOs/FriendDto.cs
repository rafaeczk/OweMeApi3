namespace OweMe.Modules.Friends.Core.DTOs;

internal record FriendDto(Guid Id, string Email, string DisplayName, Guid? DirectGroupId, DateTime FriendsSince);
