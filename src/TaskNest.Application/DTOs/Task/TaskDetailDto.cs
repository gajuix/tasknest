using TaskNest.Application.DTOs.Attachment;
using TaskNest.Application.DTOs.Comment;
using TaskNest.Application.DTOs.Label;
using TaskNest.Application.DTOs.Subtask;
using TaskNest.Application.DTOs.TimeEntry;

namespace TaskNest.Application.DTOs.Task;

/// <summary>
/// GET /api/tasks/{id} tam detay yanıtı.
/// Subtasks, Comments, Attachments, TimeEntries doğrudan gömülüdür —
/// frontend ek istek yapmadan dialog'u render edebilir.
/// </summary>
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
    IReadOnlyList<SubtaskDto> Subtasks,
    IReadOnlyList<CommentDto> Comments,
    IReadOnlyList<AttachmentDto> Attachments,
    IReadOnlyList<TimeEntryDto> TimeEntries,
    int TotalTimeSeconds,
    DateTime CreatedAt);
