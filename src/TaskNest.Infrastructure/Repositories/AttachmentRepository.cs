using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

public class AttachmentRepository : GenericRepository<Attachment>, IAttachmentRepository
{
    public AttachmentRepository(TaskNestDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Attachment>> GetByTaskAsync(Guid taskId, CancellationToken ct = default)
    {
        return await _context.Attachments
            .Where(a => a.TaskItemId == taskId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Attachment>> GetExpiredSoftDeletedAsync(
        DateTime cutoff, CancellationToken ct = default)
    {
        return await _context.Attachments
            .IgnoreQueryFilters()
            .Where(a => a.IsDeleted && a.DeletedAt.HasValue && a.DeletedAt < cutoff)
            .ToListAsync(ct);
    }
}
