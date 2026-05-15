namespace TaskNest.Application.DTOs.List;

public record ListDto(
    Guid Id,
    string Name,
    string Color,
    decimal Position,
    int? WipLimit,
    Guid BoardId);
