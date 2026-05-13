using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;
using ListEntity = TaskNest.Core.Entities.List;

namespace TaskNest.Infrastructure.Repositories;

public class BoardRepository : GenericRepository<Board>, IBoardRepository
{
    public BoardRepository(TaskNestDbContext context) : base(context) { }

    public async Task<Board?> GetWithListsAndTasksAsync(Guid id, CancellationToken ct = default)
    {
        return await _context.Boards
            .Include(b => b.Lists.Where(l => !l.IsDeleted).OrderBy(l => l.Position))
                .ThenInclude((ListEntity l) => l.Tasks.Where(t => !t.IsDeleted).OrderBy(t => t.Position))
                    .ThenInclude(t => t.AssigneeUser)
            .Include(b => b.Lists.Where(l => !l.IsDeleted).OrderBy(l => l.Position))
                .ThenInclude((ListEntity l) => l.Tasks.Where(t => !t.IsDeleted).OrderBy(t => t.Position))
                    .ThenInclude(t => t.TaskLabels.Where(tl => !tl.IsDeleted))
                        .ThenInclude(tl => tl.Label)
            .FirstOrDefaultAsync(b => b.Id == id, ct);
    }
}
