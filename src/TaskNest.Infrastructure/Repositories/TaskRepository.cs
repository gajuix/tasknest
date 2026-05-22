using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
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

    public async Task<TaskItem?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.TaskItems
            .Include(t => t.List)
            .Include(t => t.AssigneeUser)
            .Include(t => t.CreatedByUser)
            .Include(t => t.Subtasks.Where(s => !s.IsDeleted).OrderBy(s => s.Position))
            .Include(t => t.TaskLabels.Where(tl => !tl.IsDeleted))
                .ThenInclude(tl => tl.Label)
            .Include(t => t.TaskAssignees.Where(ta => !ta.IsDeleted))
                .ThenInclude(ta => ta.User)
            .Include(t => t.TimeEntries.Where(te => !te.IsDeleted))
            .Include(t => t.Comments.Where(c => !c.IsDeleted))
                .ThenInclude(c => c.AuthorUser)
            .Include(t => t.Attachments.Where(a => !a.IsDeleted))
            .FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<TaskItem?> GetWithDetailsAsync(Guid id, CancellationToken ct = default)
        => await GetByIdWithDetailsAsync(id, ct);

    public async Task ReorderInListAsync(Guid listId, CancellationToken ct = default)
    {
        var tasks = await _context.TaskItems
            .Where(t => t.ListId == listId)
            .OrderBy(t => t.Position)
            .ToListAsync(ct);

        for (int i = 0; i < tasks.Count; i++)
            tasks[i].Position = (i + 1) * 100m;
    }

    public async Task<(int Total, int Completed)> GetCountsByProjectAsync(
        Guid projectId, CancellationToken ct = default)
    {
        var total = await _context.TaskItems.CountAsync(t => t.ProjectId == projectId, ct);
        var completed = await _context.TaskItems
            .CountAsync(t => t.ProjectId == projectId && t.IsCompleted, ct);
        return (total, completed);
    }

    public async Task<decimal?> GetMaxPositionInListAsync(Guid listId, CancellationToken ct = default)
    {
        return await _context.TaskItems
            .Where(t => t.ListId == listId)
            .MaxAsync(t => (decimal?)t.Position, ct);
    }

    public async Task<decimal?> GetFirstPositionInListAsync(Guid listId, CancellationToken ct = default)
    {
        return await _context.TaskItems
            .Where(t => t.ListId == listId)
            .MinAsync(t => (decimal?)t.Position, ct);
    }

    public async Task<(decimal AfterPos, decimal? NextPos)> GetNeighborPositionsAfterAsync(
        Guid listId, Guid afterTaskId, Guid movingTaskId, CancellationToken ct = default)
    {
        var tasks = await _context.TaskItems
            .Where(t => t.ListId == listId && t.Id != movingTaskId)
            .OrderBy(t => t.Position)
            .Select(t => new { t.Id, t.Position })
            .ToListAsync(ct);

        var afterTask = tasks.FirstOrDefault(t => t.Id == afterTaskId)
            ?? throw new Core.Exceptions.EntityNotFoundException("Task", afterTaskId);

        var idx = tasks.IndexOf(afterTask);
        decimal? nextPos = idx + 1 < tasks.Count ? tasks[idx + 1].Position : null;
        return (afterTask.Position, nextPos);
    }

    public async Task<(decimal? PrevPos, decimal BeforePos)> GetNeighborPositionsBeforeAsync(
        Guid listId, Guid beforeTaskId, Guid movingTaskId, CancellationToken ct = default)
    {
        var tasks = await _context.TaskItems
            .Where(t => t.ListId == listId && t.Id != movingTaskId)
            .OrderBy(t => t.Position)
            .Select(t => new { t.Id, t.Position })
            .ToListAsync(ct);

        var beforeTask = tasks.FirstOrDefault(t => t.Id == beforeTaskId)
            ?? throw new Core.Exceptions.EntityNotFoundException("Task", beforeTaskId);

        var idx = tasks.IndexOf(beforeTask);
        decimal? prevPos = idx - 1 >= 0 ? tasks[idx - 1].Position : null;
        return (prevPos, beforeTask.Position);
    }

    public async Task<(IReadOnlyList<TaskItem> Tasks, int TotalCount)> GetMyTasksPagedAsync(
        Guid userId, string status, int page, int pageSize, CancellationToken ct = default)
    {
        // Hem primary assignee hem de TaskAssignees join tablosundaki atananları kapsar
        var query = _context.TaskItems
            .Where(t => t.AssigneeUserId == userId
                     || t.TaskAssignees.Any(ta => ta.UserId == userId && !ta.IsDeleted))
            .AsQueryable();

        query = status switch
        {
            "completed" => query.Where(t => t.IsCompleted),
            "open" => query.Where(t => !t.IsCompleted),
            _ => query
        };

        var total = await query.CountAsync(ct);
        var tasks = await query
            .Include(t => t.TaskLabels.Where(tl => !tl.IsDeleted)).ThenInclude(tl => tl.Label)
            .Include(t => t.TaskAssignees.Where(ta => !ta.IsDeleted)).ThenInclude(ta => ta.User)
            .Include(t => t.AssigneeUser)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (tasks, total);
    }

    public async Task<(IReadOnlyList<TaskItem> Tasks, int TotalCount)> SearchAsync(
        string? query, Guid? projectId, Guid? assigneeUserId, string? priority,
        Guid? labelId, DateTime? dueBefore, DateTime? dueAfter,
        int page, int pageSize, CancellationToken ct = default)
    {
        var q = _context.TaskItems.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var s = query.ToLower().Trim();
            q = q.Where(t => t.Title.ToLower().Contains(s) ||
                             (t.Description != null && t.Description.ToLower().Contains(s)));
        }

        if (projectId.HasValue) q = q.Where(t => t.ProjectId == projectId.Value);
        if (assigneeUserId.HasValue) q = q.Where(t => t.AssigneeUserId == assigneeUserId.Value);
        if (!string.IsNullOrWhiteSpace(priority) && Enum.TryParse<TaskPriority>(priority, out var prio))
            q = q.Where(t => t.Priority == prio);
        if (labelId.HasValue)
            q = q.Where(t => t.TaskLabels.Any(tl => tl.LabelId == labelId.Value && !tl.IsDeleted));
        if (dueBefore.HasValue) q = q.Where(t => t.DueDate <= dueBefore.Value);
        if (dueAfter.HasValue) q = q.Where(t => t.DueDate >= dueAfter.Value);

        var total = await q.CountAsync(ct);
        var tasks = await q
            .Include(t => t.TaskLabels.Where(tl => !tl.IsDeleted)).ThenInclude(tl => tl.Label)
            .Include(t => t.AssigneeUser)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (tasks, total);
    }
}
