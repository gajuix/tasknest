namespace TaskNest.Application.DTOs.Subtask;

public record SubtaskDto(
    Guid Id,
    Guid TaskItemId,
    string Title,
    decimal Position,
    bool IsCompleted,
    DateTime? CompletedAt,
    DateTime CreatedAt);
