using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface IWorkspaceRepository : IGenericRepository<Workspace>
{
    /// <summary>
    /// Kullanıcının görebildiği workspace'leri döner.
    /// allVisible=true: Owner/Admin tüm workspace'leri görür.
    /// allVisible=false: Sadece üye olduğu workspace'ler.
    /// </summary>
    Task<IReadOnlyList<Workspace>> GetVisibleToUserAsync(Guid userId, bool allVisible, CancellationToken ct = default);

    Task<Workspace?> GetWithMembersAsync(Guid workspaceId, CancellationToken ct = default);

    Task<bool> IsMemberAsync(Guid workspaceId, Guid userId, CancellationToken ct = default);

    Task<WorkspaceMember?> GetMembershipAsync(Guid workspaceId, Guid userId, CancellationToken ct = default);

    Task<int> GetAdminCountAsync(Guid workspaceId, CancellationToken ct = default);
}
