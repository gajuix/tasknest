namespace TaskNest.Application.DTOs.TimeEntry;

public record UpdateTimeEntryDto(
    DateTime StartedAt,
    DateTime? EndedAt = null,
    string? Note = null);
