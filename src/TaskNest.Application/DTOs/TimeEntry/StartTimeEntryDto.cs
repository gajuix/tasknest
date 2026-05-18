namespace TaskNest.Application.DTOs.TimeEntry;

public record StartTimeEntryDto(Guid TaskItemId, string? Note = null);
