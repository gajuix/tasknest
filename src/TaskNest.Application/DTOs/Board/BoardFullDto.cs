using TaskNest.Application.DTOs.List;

namespace TaskNest.Application.DTOs.Board;

/// <summary>Kanban rendering için tam board verisi — listler ve task'larıyla.</summary>
public record BoardFullDto(
    Guid Id,
    string Name,
    string? Description,
    Guid ProjectId,
    string ProjectName,
    IReadOnlyList<ListWithTasksDto> Lists);
