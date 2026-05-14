namespace TaskNest.Application.DTOs.Project;

public record ProjectDetailDto(
    Guid Id,
    string Name,
    string? Description,
    string Color,
    string? Icon,
    string Status,
    Guid WorkspaceId,
    string WorkspaceName,
    DateTime? StartDate,
    DateTime? EndDate,
    DateTime CreatedAt,
    IReadOnlyList<ProjectMemberDto> Members);
