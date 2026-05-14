namespace TaskNest.Application.DTOs.Workspace;

public record UpdateWorkspaceDto(
    string Name,
    string? Description,
    string Color);
