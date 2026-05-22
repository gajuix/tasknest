using TaskNest.Application.DTOs.Label;

namespace TaskNest.Application.DTOs.Task;

public record TaskDto(
    Guid Id,
    string Title,
    string? Description,
    string Priority,
    DateTime? DueDate,
    bool IsCompleted,
    DateTime? CompletedAt,
    decimal Position,
    Guid ListId,
    Guid ProjectId,
    string? ExternalUuid,
    Guid? AssigneeUserId,
    string? AssigneeName,
    string? AssigneeAvatarUrl,
    int EstimatedMinutes,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<AssigneeDto> Assignees,
    DateTime CreatedAt);
