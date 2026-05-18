using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

public class CommentRepository : GenericRepository<Comment>, ICommentRepository
{
    public CommentRepository(TaskNestDbContext context) : base(context) { }

    public async Task<(IReadOnlyList<Comment> Comments, int TotalCount)> GetByTaskPagedAsync(
        Guid taskId, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _context.Comments
            .Where(c => c.TaskItemId == taskId)
            .Include(c => c.AuthorUser)
            .OrderBy(c => c.CreatedAt);

        var total = await query.CountAsync(ct);
        var comments = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (comments, total);
    }

    public async Task<Comment?> GetByIdWithAuthorAsync(Guid commentId, CancellationToken ct = default)
    {
        return await _context.Comments
            .Include(c => c.AuthorUser)
            .FirstOrDefaultAsync(c => c.Id == commentId, ct);
    }
}
