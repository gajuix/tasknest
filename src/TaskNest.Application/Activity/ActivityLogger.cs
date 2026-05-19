using Microsoft.Extensions.Logging;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Interfaces;

namespace TaskNest.Application.Activity;

public class ActivityLogger : IActivityLogger
{
    private readonly IUnitOfWork _uow;
    private readonly ITenantProvider _tenantProvider;
    private readonly ILogger<ActivityLogger> _logger;

    public ActivityLogger(IUnitOfWork uow, ITenantProvider tenantProvider, ILogger<ActivityLogger> logger)
    {
        _uow = uow;
        _tenantProvider = tenantProvider;
        _logger = logger;
    }

    public async Task LogAsync(
        Guid actorUserId,
        ActivityAction action,
        string entityType,
        Guid entityId,
        Guid? contextProjectId = null,
        Guid? contextWorkspaceId = null,
        string? metadataJson = null,
        CancellationToken ct = default)
    {
        try
        {
            var tenantId = _tenantProvider.TenantId ?? Guid.Empty;
            var log = new ActivityLog
            {
                TenantId = tenantId,
                ActorUserId = actorUserId,
                Action = action,
                EntityType = entityType,
                EntityId = entityId,
                ContextProjectId = contextProjectId,
                ContextWorkspaceId = contextWorkspaceId,
                MetadataJson = metadataJson,
            };
            await _uow.Repository<ActivityLog>().AddAsync(log, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "ActivityLog yazılamadı (action={Action}, entityType={EntityType}, entityId={EntityId})",
                action, entityType, entityId);
        }
    }
}
