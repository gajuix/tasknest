namespace TaskNest.Application.DTOs.List;

public record ReorderListsDto(Guid BoardId, IReadOnlyList<Guid> OrderedListIds);
