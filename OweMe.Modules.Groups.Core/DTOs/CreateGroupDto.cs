namespace OweMe.Modules.Groups.Core.DTOs;

internal record CreateGroupDto(string Name, List<Guid>? MemberAccountIds, List<string>? GhostNames);
