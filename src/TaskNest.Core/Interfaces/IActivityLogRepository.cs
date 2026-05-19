using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface IActivityLogRepository : IGenericRepository<ActivityLog>
{
    Task<(IReadOnlyList<ActivityLog> Items, int TotalCount)> GetByProjectPagedAsync(
        Guid projectId, int page, int pageSize, CancellationToken ct = default);

    Task<(IReadOnlyList<ActivityLog> Items, int TotalCount)> GetByUserPagedAsync(
        Guid userId, int page, int pageSize, CancellationToken ct = default);
}
