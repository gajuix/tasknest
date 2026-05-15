namespace TaskNest.Application.DTOs.List;

public record CreateListDto(
    Guid BoardId,
    string Name,
    string Color = "#94A3B8",
    int? WipLimit = null);
