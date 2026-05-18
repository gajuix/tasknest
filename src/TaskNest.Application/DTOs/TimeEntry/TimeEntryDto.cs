namespace TaskNest.Application.DTOs.TimeEntry;

public record TimeEntryDto(
    Guid Id,
    Guid TaskItemId,
    Guid UserId,
    DateTime StartedAt,
    DateTime? EndedAt,
    int DurationSeconds,
    string? Note,
    bool IsRunning,
    DateTime CreatedAt);
