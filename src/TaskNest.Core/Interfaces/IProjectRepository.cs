using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface IProjectRepository : IGenericRepository<Project>
{
    Task<IReadOnlyList<Project>> GetByWorkspaceAsync(Guid workspaceId, CancellationToken ct = default);
    Task<Project?> GetWithMembersAsync(Guid projectId, CancellationToken ct = default);
    Task<IReadOnlyList<ProjectMember>> GetMembersAsync(Guid projectId, CancellationToken ct = default);
    Task<bool> IsMemberAsync(Guid projectId, Guid userId, CancellationToken ct = default);
    Task<ProjectMember?> GetMembershipAsync(Guid projectId, Guid userId, CancellationToken ct = default);
    Task<bool> HasOpenTasksAsync(Guid projectId, CancellationToken ct = default);
    Task<int> GetAdminCountAsync(Guid projectId, CancellationToken ct = default);
}
