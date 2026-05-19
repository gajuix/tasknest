using TaskNest.Core.Enums;

namespace TaskNest.Application.DTOs.Notification;

public record NotificationDto(
    Guid Id,
    Guid? ActorUserId,
    string? ActorFullName,
    string? ActorAvatarUrl,
    NotificationType Type,
    string Title,
    string Body,
    string? Link,
    Guid? RelatedTaskItemId,
    Guid? RelatedProjectId,
    bool IsRead,
    DateTime? ReadAt,
    DateTime CreatedAt);
