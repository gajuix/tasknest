namespace TaskNest.Application.DTOs.Label;

public record CreateLabelDto(
    Guid ProjectId,
    string Name,
    string Color = "#94A3B8");
