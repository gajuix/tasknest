using TaskNest.Core.Enums;

namespace TaskNest.Application.Activity;

/// <summary>
/// Activity log kaydı oluşturur. Transactional: AddAsync çağırır, SaveChangesAsync çağırmaz.
/// Çağıran servis SaveChangesAsync ile hem business mutation hem de logu birlikte commit eder.
/// </summary>
public interface IActivityLogger
{
    Task LogAsync(
        Guid actorUserId,
        ActivityAction action,
        string entityType,
        Guid entityId,
        Guid? contextProjectId = null,
        Guid? contextWorkspaceId = null,
        string? metadataJson = null,
        CancellationToken ct = default);
}
