namespace TaskNest.Application.DTOs.Task;

/// <summary>AssigneeUserId null ise görev unassign edilir.</summary>
public record AssignTaskDto(Guid? AssigneeUserId);
