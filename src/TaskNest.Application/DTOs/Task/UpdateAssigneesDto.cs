namespace TaskNest.Application.DTOs.Task;

/// <summary>PUT /api/tasks/{id}/assignees — tüm atananları değiştirir.</summary>
public record UpdateAssigneesDto(IReadOnlyList<Guid> AssigneeUserIds);
