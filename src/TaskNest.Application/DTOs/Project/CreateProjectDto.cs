namespace TaskNest.Application.DTOs.Project;

public record CreateProjectDto(
    Guid WorkspaceId,
    string Name,
    string? Description = null,
    string Color = "#7C3AED",
    string? Icon = null,
    DateTime? StartDate = null,
    DateTime? EndDate = null);
