namespace TaskNest.Application.DTOs.Label;

public record LabelDto(
    Guid Id,
    string Name,
    string Color,
    Guid ProjectId);
