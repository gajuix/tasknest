namespace TaskNest.Application.DTOs.Task;

public record UpdateTaskDto(
    string Title,
    string? Description,
    string Priority,
    DateTime? DueDate,
    int EstimatedMinutes);
