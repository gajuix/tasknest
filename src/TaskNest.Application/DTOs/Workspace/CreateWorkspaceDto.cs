namespace TaskNest.Application.DTOs.Workspace;

public record CreateWorkspaceDto(
    string Name,
    string? Description,
    string Color = "#7C3AED");
