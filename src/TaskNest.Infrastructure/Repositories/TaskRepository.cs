using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

public class TaskRepository : GenericRepository<TaskItem>, ITaskRepository
{
    public TaskRepository(TaskNestDbContext context) : base(context) { }

    public async Task<IReadOnlyList<TaskItem>> GetByListAsync(Guid listId, CancellationToken ct = default)
    {
        return await _context.TaskItems
            .Where(t => t.ListId == listId)
            .OrderBy(t => t.Position)
            .Include(t => t.AssigneeUser)
            .Include(t => t.TaskLabels).ThenInclude(tl => tl.Label)
            .ToListAsync(ct);
    }

    public async Task<TaskItem?> GetWithDetailsAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.TaskItems
            .Include(t => t.AssigneeUser)
            .Include(t => t.CreatedByUser)
            .Include(t => t.Subtasks.Where(s => !s.IsDeleted).OrderBy(s => s.Position))
            .Include(t => t.TaskLabels.Where(tl => !tl.IsDeleted))
                .ThenInclude(tl => tl.Label)
            .Include(t => t.TimeEntries.Where(te => !te.IsDeleted))
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task ReorderInListAsync(Guid listId, CancellationToken ct = default)
    {
        var tasks = await _context.TaskItems
            .Where(t => t.ListId == listId)
            .OrderBy(t => t.Position)
            .ToListAsync(ct);

        for (int i = 0; i < tasks.Count; i++)
        {
            tasks[i].Position = (i + 1) * 100m;
        }
    }

    public async Task<(int Total, int Completed)> GetCountsByProjectAsync(Guid projectId, CancellationToken ct = default)
    {
        var total = await _context.TaskItems.CountAsync(t => t.ProjectId == projectId, ct);
        var completed = await _context.TaskItems.CountAsync(t => t.ProjectId == projectId && t.IsCompleted, ct);
        return (total, completed);
    }
}
