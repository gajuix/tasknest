using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;
using ListEntity = TaskNest.Core.Entities.List;

namespace TaskNest.Infrastructure.Repositories;

public class ListRepository : GenericRepository<ListEntity>, IListRepository
{
    public ListRepository(TaskNestDbContext context) : base(context) { }

    public async Task<IReadOnlyList<ListEntity>> GetByBoardOrderedAsync(Guid boardId, CancellationToken ct = default)
    {
        return await _context.Lists
            .Where(l => l.BoardId == boardId)
            .OrderBy(l => l.Position)
            .ToListAsync(ct);
    }

    public async Task<decimal?> GetMaxPositionByBoardAsync(Guid boardId, CancellationToken ct = default)
    {
        return await _context.Lists
            .Where(l => l.BoardId == boardId)
            .MaxAsync(l => (decimal?)l.Position, ct);
    }

    public async Task<decimal?> GetFirstPositionByBoardAsync(Guid boardId, CancellationToken ct = default)
    {
        return await _context.Lists
            .Where(l => l.BoardId == boardId)
            .MinAsync(l => (decimal?)l.Position, ct);
    }
}
