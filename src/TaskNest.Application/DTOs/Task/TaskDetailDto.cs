using TaskNest.Application.DTOs.Label;

namespace TaskNest.Application.DTOs.Task;

/// <summary>DUR 8'de Subtask/Comment detayları eklenecek; şimdilik count ve özet yeterli.</summary>
public record SubtaskSummaryDto(Guid Id, string Title, bool IsCompleted, decimal Position);

public record TaskDetailDto(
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
    Guid CreatedByUserId,
    string CreatedByName,
    int EstimatedMinutes,
    IReadOnlyList<LabelDto> Labels,
    IReadOnlyList<SubtaskSummaryDto> Subtasks,
    int CommentCount,
    int AttachmentCount,
    int TotalTimeSeconds,
    DateTime CreatedAt);
