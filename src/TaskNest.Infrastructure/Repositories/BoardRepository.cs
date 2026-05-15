using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;
using ListEntity = TaskNest.Core.Entities.List;

namespace TaskNest.Infrastructure.Repositories;

public class BoardRepository : GenericRepository<Board>, IBoardRepository
{
    public BoardRepository(TaskNestDbContext context) : base(context) { }

    /// <summary>
    /// Kanban rendering için tek sorguda board + listler + task'lar (assignee, etiketler, subtask/yorum/ek sayıları).
    /// Project navigation da include edilir (BoardFullDto.ProjectName için).
    /// </summary>
    public async Task<Board?> GetWithListsAndTasksAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Boards
            .Include(b => b.Project)
            .Include(b => b.Lists.Where(l => !l.IsDeleted).OrderBy(l => l.Position))
                .ThenInclude((ListEntity l) => l.Tasks.Where(t => !t.IsDeleted).OrderBy(t => t.Position))
                    .ThenInclude(t => t.AssigneeUser)
            .Include(b => b.Lists.Where(l => !l.IsDeleted).OrderBy(l => l.Position))
                .ThenInclude((ListEntity l) => l.Tasks.Where(t => !t.IsDeleted).OrderBy(t => t.Position))
                    .ThenInclude(t => t.TaskLabels.Where(tl => !tl.IsDeleted))
                        .ThenInclude(tl => tl.Label)
            .Include(b => b.Lists.Where(l => !l.IsDeleted).OrderBy(l => l.Position))
                .ThenInclude((ListEntity l) => l.Tasks.Where(t => !t.IsDeleted).OrderBy(t => t.Position))
                    .ThenInclude(t => t.Subtasks.Where(s => !s.IsDeleted))
            .Include(b => b.Lists.Where(l => !l.IsDeleted).OrderBy(l => l.Position))
                .ThenInclude((ListEntity l) => l.Tasks.Where(t => !t.IsDeleted).OrderBy(t => t.Position))
                    .ThenInclude(t => t.Comments.Where(c => !c.IsDeleted))
            .Include(b => b.Lists.Where(l => !l.IsDeleted).OrderBy(l => l.Position))
                .ThenInclude((ListEntity l) => l.Tasks.Where(t => !t.IsDeleted).OrderBy(t => t.Position))
                    .ThenInclude(t => t.Attachments.Where(a => !a.IsDeleted))
            .FirstOrDefaultAsync(b => b.Id == id, ct);
    }

    public async Task<decimal?> GetMaxPositionByProjectAsync(Guid projectId, CancellationToken ct = default)
    {
        return await _context.Boards
            .Where(b => b.ProjectId == projectId)
            .MaxAsync(b => (decimal?)b.Position, ct);
    }

    public async Task<IReadOnlyList<Board>> GetByProjectOrderedAsync(Guid projectId, CancellationToken ct = default)
    {
        return await _context.Boards
            .Where(b => b.ProjectId == projectId)
            .OrderBy(b => b.Position)
            .ToListAsync(ct);
    }
}
