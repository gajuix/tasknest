using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

public class SubtaskRepository : GenericRepository<Subtask>, ISubtaskRepository
{
    public SubtaskRepository(TaskNestDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Subtask>> GetByTaskOrderedAsync(Guid taskId, CancellationToken ct = default)
    {
        return await _context.Subtasks
            .Where(s => s.TaskItemId == taskId)
            .OrderBy(s => s.Position)
            .ToListAsync(ct);
    }

    public async Task<decimal?> GetMaxPositionInTaskAsync(Guid taskId, CancellationToken ct = default)
    {
        return await _context.Subtasks
            .Where(s => s.TaskItemId == taskId)
            .MaxAsync(s => (decimal?)s.Position, ct);
    }
}
