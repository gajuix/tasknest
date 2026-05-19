using TaskNest.Core.Enums;

namespace TaskNest.Application.DTOs.ActivityLog;

public record ActivityLogDto(
    Guid Id,
    Guid ActorUserId,
    string ActorFullName,
    string? ActorAvatarUrl,
    ActivityAction Action,
    string EntityType,
    Guid EntityId,
    Guid? ContextProjectId,
    Guid? ContextWorkspaceId,
    string? MetadataJson,
    DateTime CreatedAt);
