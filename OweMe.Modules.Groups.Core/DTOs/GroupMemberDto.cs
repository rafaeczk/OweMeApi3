namespace OweMe.Modules.Groups.Core.DTOs;

internal record GroupMemberDto(
    Guid Id,
    Guid? AccountId,
    string? DisplayName,
    string? Email,
    string? GhostName,
    bool IsGhost,
    Guid AddedBy,
    DateTime AddedAt);
