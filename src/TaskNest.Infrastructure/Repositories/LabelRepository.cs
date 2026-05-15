using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

public class LabelRepository : GenericRepository<Label>, ILabelRepository
{
    public LabelRepository(TaskNestDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Label>> GetByProjectAsync(Guid projectId, CancellationToken ct = default)
    {
        return await _context.Labels
            .Where(l => l.ProjectId == projectId)
            .OrderBy(l => l.Name)
            .ToListAsync(ct);
    }

    public async Task<bool> ExistsByNameAsync(Guid projectId, string name, CancellationToken ct = default)
    {
        return await _context.Labels
            .AnyAsync(l => l.ProjectId == projectId &&
                           l.Name.ToLower() == name.ToLower(), ct);
    }
}
