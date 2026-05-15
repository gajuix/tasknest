using TaskNest.Application.DTOs.Label;

namespace TaskNest.Application.DTOs.Task;

/// <summary>Kanban board görünümü için task kartı. Tam task detayı değil — subtask/yorum sayısı ve etiketler yeter.</summary>
public record TaskCardDto(
    Guid Id,
    string Title,
    string Priority,
    DateTime? DueDate,
    bool IsCompleted,
    decimal Position,
    Guid? AssigneeUserId,
    string? AssigneeName,
    string? AssigneeAvatarUrl,
    int SubtaskCount,
    int SubtaskCompletedCount,
    int CommentCount,
    int AttachmentCount,
    IReadOnlyList<LabelDto> Labels);
