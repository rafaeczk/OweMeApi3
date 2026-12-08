namespace OweMe.Modules.Groups.Core.DTOs;

internal record GroupDto(
    Guid Id,
    string Type,
    string? Name,
    DateTime CreatedAt,
    DateTime? ArchivedAt,
    List<GroupMemberDto> Members);
