using TaskNest.Application.Common;
using TaskNest.Application.DTOs.ActivityLog;

namespace TaskNest.Application.Activity;

public interface IActivityService
{
    Task<PagedResultDto<ActivityLogDto>> GetByProjectAsync(
        Guid userId, Guid projectId, int page, int pageSize, CancellationToken ct = default);

    Task<PagedResultDto<ActivityLogDto>> GetByUserAsync(
        Guid userId, int page, int pageSize, CancellationToken ct = default);
}
