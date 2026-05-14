using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

public class ProjectRepository : GenericRepository<Project>, IProjectRepository
{
    public ProjectRepository(TaskNestDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Project>> GetByWorkspaceAsync(Guid workspaceId, CancellationToken ct = default)
    {
        return await _context.Projects
            .Include(p => p.Workspace)
            .Include(p => p.Members)
            .Where(p => p.WorkspaceId == workspaceId)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
    }

    public async Task<Project?> GetWithMembersAsync(Guid projectId, CancellationToken ct = default)
    {
        return await _context.Projects
            .Include(p => p.Workspace)
            .Include(p => p.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(p => p.Id == projectId, ct);
    }

    public async Task<IReadOnlyList<ProjectMember>> GetMembersAsync(Guid projectId, CancellationToken ct = default)
    {
        return await _context.ProjectMembers
            .Include(pm => pm.User)
            .Where(pm => pm.ProjectId == projectId)
            .ToListAsync(ct);
    }

    public async Task<bool> IsMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default)
    {
        return await _context.ProjectMembers
            .AnyAsync(m => m.ProjectId == projectId && m.UserId == userId, ct);
    }

    public async Task<ProjectMember?> GetMembershipAsync(Guid projectId, Guid userId, CancellationToken ct = default)
    {
        return await _context.ProjectMembers
            .FirstOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == userId, ct);
    }

    public async Task<bool> HasOpenTasksAsync(Guid projectId, CancellationToken ct = default)
    {
        return await _context.TaskItems
            .AnyAsync(t => t.ProjectId == projectId && !t.IsCompleted, ct);
    }

    public async Task<int> GetAdminCountAsync(Guid projectId, CancellationToken ct = default)
    {
        return await _context.ProjectMembers
            .CountAsync(m => m.ProjectId == projectId && m.Role == MembershipRoles.Admin, ct);
    }
}
