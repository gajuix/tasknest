namespace TaskNest.Application.DTOs.Task;

public record CreateTaskDto(
    Guid ListId,
    string Title,
    string? Description = null,
    string Priority = "Normal",
    DateTime? DueDate = null,
    Guid? AssigneeUserId = null,
    IReadOnlyList<Guid>? LabelIds = null,
    int EstimatedMinutes = 0);
