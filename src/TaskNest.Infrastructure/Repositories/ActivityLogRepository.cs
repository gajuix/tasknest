using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

public class ActivityLogRepository : GenericRepository<ActivityLog>, IActivityLogRepository
{
    public ActivityLogRepository(TaskNestDbContext context) : base(context) { }

    public async Task<(IReadOnlyList<ActivityLog> Items, int TotalCount)> GetByProjectPagedAsync(
        Guid projectId, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _context.ActivityLogs
            .Where(a => a.ContextProjectId == projectId)
            .Include(a => a.ActorUser)
            .OrderByDescending(a => a.CreatedAt);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<(IReadOnlyList<ActivityLog> Items, int TotalCount)> GetByUserPagedAsync(
        Guid userId, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _context.ActivityLogs
            .Where(a => a.ActorUserId == userId)
            .Include(a => a.ActorUser)
            .OrderByDescending(a => a.CreatedAt);

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }
}
