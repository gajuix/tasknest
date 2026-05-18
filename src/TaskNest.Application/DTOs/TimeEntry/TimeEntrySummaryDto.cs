namespace TaskNest.Application.DTOs.TimeEntry;

public record TimeEntrySummaryDto(
    IReadOnlyList<TimeEntryDto> Entries,
    int TotalCount,
    int TotalSeconds,
    int Page,
    int PageSize,
    int TotalPages);
