namespace TaskNest.Application.DTOs.List;

public record UpdateListDto(string Name, string Color, int? WipLimit = null);
