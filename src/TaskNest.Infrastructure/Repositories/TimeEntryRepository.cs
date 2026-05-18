using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

public class TimeEntryRepository : GenericRepository<TimeEntry>, ITimeEntryRepository
{
    public TimeEntryRepository(TaskNestDbContext context) : base(context) { }

    public async Task<TimeEntry?> GetRunningByUserAsync(Guid userId, CancellationToken ct = default)
    {
        // EndedAt IS NULL = çalışan timer
        return await _context.TimeEntries
            .FirstOrDefaultAsync(te => te.UserId == userId && te.EndedAt == null, ct);
    }

    public async Task<(IReadOnlyList<TimeEntry> Entries, int TotalCount, int TotalSeconds)> GetByTaskPagedAsync(
        Guid taskId, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _context.TimeEntries
            .Where(te => te.TaskItemId == taskId)
            .OrderByDescending(te => te.StartedAt);

        var total = await query.CountAsync(ct);
        var totalSeconds = await _context.TimeEntries
            .Where(te => te.TaskItemId == taskId && te.EndedAt != null)
            .SumAsync(te => (int?)te.DurationSeconds, ct) ?? 0;

        var entries = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (entries, total, totalSeconds);
    }

    public async Task<int> GetTotalSecondsByTaskAsync(Guid taskId, CancellationToken ct = default)
    {
        return await _context.TimeEntries
            .Where(te => te.TaskItemId == taskId && te.EndedAt != null)
            .SumAsync(te => (int?)te.DurationSeconds, ct) ?? 0;
    }
}
