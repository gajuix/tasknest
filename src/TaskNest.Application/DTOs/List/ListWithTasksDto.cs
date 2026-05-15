using TaskNest.Application.DTOs.Task;

namespace TaskNest.Application.DTOs.List;

/// <summary>Board full view içinde kullanılır — task'larıyla birlikte liste.</summary>
public record ListWithTasksDto(
    Guid Id,
    string Name,
    string Color,
    decimal Position,
    int? WipLimit,
    IReadOnlyList<TaskCardDto> Tasks);
