using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

public class WorkspaceRepository : GenericRepository<Workspace>, IWorkspaceRepository
{
    public WorkspaceRepository(TaskNestDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Workspace>> GetVisibleToUserAsync(
        Guid userId, bool allVisible, CancellationToken ct = default)
    {
        var query = _context.Workspaces
            .Include(w => w.Members)
            .Include(w => w.Projects)
            .AsQueryable();

        if (!allVisible)
            query = query.Where(w => w.Members.Any(m => m.UserId == userId));

        return await query.OrderBy(w => w.Name).ToListAsync(ct);
    }

    public async Task<Workspace?> GetWithMembersAsync(Guid workspaceId, CancellationToken ct = default)
    {
        return await _context.Workspaces
            .Include(w => w.Members).ThenInclude(m => m.User)
            .Include(w => w.Projects)
            .FirstOrDefaultAsync(w => w.Id == workspaceId, ct);
    }

    public async Task<bool> IsMemberAsync(Guid workspaceId, Guid userId, CancellationToken ct = default)
    {
        return await _context.WorkspaceMembers
            .AnyAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, ct);
    }

    public async Task<WorkspaceMember?> GetMembershipAsync(Guid workspaceId, Guid userId, CancellationToken ct = default)
    {
        return await _context.WorkspaceMembers
            .FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, ct);
    }

    public async Task<int> GetAdminCountAsync(Guid workspaceId, CancellationToken ct = default)
    {
        return await _context.WorkspaceMembers
            .CountAsync(m => m.WorkspaceId == workspaceId && m.Role == MembershipRoles.Admin, ct);
    }
}
