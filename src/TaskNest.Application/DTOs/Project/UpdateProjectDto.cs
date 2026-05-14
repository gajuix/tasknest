namespace TaskNest.Application.DTOs.Project;

public record UpdateProjectDto(
    string Name,
    string? Description,
    string Color,
    string? Icon,
    string Status,
    DateTime? StartDate,
    DateTime? EndDate);
