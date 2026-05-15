namespace TaskNest.Application.DTOs.Board;

public record BoardDto(
    Guid Id,
    string Name,
    string? Description,
    decimal Position,
    Guid ProjectId,
    DateTime CreatedAt);
