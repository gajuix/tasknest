namespace TaskNest.Application.DTOs.Project;

public record ProjectDto(
    Guid Id,
    string Name,
    string? Description,
    string Color,
    string? Icon,
    string Status,
    Guid WorkspaceId,
    string WorkspaceName,
    int TaskCount,
    int CompletedTaskCount,
    string MyRole,
    DateTime CreatedAt);
