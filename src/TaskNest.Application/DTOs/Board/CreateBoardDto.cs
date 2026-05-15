namespace TaskNest.Application.DTOs.Board;

public record CreateBoardDto(
    Guid ProjectId,
    string Name,
    string? Description = null);
