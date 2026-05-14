namespace TaskNest.Application.DTOs.Workspace;

public record WorkspaceDetailDto(
    Guid Id,
    string Name,
    string? Description,
    string Color,
    Guid CreatedByUserId,
    DateTime CreatedAt,
    int ProjectCount,
    IReadOnlyList<WorkspaceMemberDto> Members);
