namespace TaskNest.Application.DTOs.Workspace;

public record WorkspaceDto(
    Guid Id,
    string Name,
    string? Description,
    string Color,
    int MemberCount,
    int ProjectCount,
    string MyRole,
    DateTime CreatedAt);
