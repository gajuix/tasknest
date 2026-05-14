using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using ProjectEntity = TaskNest.Core.Entities.Project;
using UserEntity = TaskNest.Core.Entities.User;

namespace TaskNest.Application.Authorization;

/// <summary>
/// Workspace ve Project yetki kontrol implementasyonu.
///
/// Erişim kuralları:
///   Tenant Owner / Admin  → her workspace ve project'e tam erişim + yönetim
///   Workspace Admin       → o workspace'i yönetebilir, içindeki projeleri yönetebilir
///   Workspace Member      → o workspace'i görebilir; project membership'e göre proje erişimi
///   Workspace Viewer      → workspace'i görebilir; read-only (henüz API katmanında kısıtlanmaz)
///   Project Admin         → projeyi yönetebilir
///   Project Member/Viewer → projeye erişebilir
/// </summary>
public class WorkspaceAuthorizationService : IWorkspaceAuthorizationService
{
    private readonly IUnitOfWork _uow;

    public WorkspaceAuthorizationService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    // ─── Workspace ────────────────────────────────────────────────────────

    public async Task<bool> CanAccessWorkspaceAsync(Guid userId, Guid workspaceId, CancellationToken ct = default)
    {
        var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return false;

        if (IsAdminOrOwner(user)) return true;

        return await _uow.Workspaces.IsMemberAsync(workspaceId, userId, ct);
    }

    public async Task<bool> CanManageWorkspaceAsync(Guid userId, Guid workspaceId, CancellationToken ct = default)
    {
        var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return false;

        if (IsAdminOrOwner(user)) return true;

        var membership = await _uow.Workspaces.GetMembershipAsync(workspaceId, userId, ct);
        return membership?.Role == MembershipRoles.Admin;
    }

    public async Task EnsureCanAccessWorkspaceAsync(Guid userId, Guid workspaceId, CancellationToken ct = default)
    {
        if (!await CanAccessWorkspaceAsync(userId, workspaceId, ct))
            throw new EntityNotFoundException("Workspace", workspaceId);
    }

    public async Task EnsureCanManageWorkspaceAsync(Guid userId, Guid workspaceId, CancellationToken ct = default)
    {
        var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) throw new EntityNotFoundException("Workspace", workspaceId);

        if (IsAdminOrOwner(user)) return;

        var membership = await _uow.Workspaces.GetMembershipAsync(workspaceId, userId, ct);

        // Workspace'i göremiyorsa: 404 (bilgi sızdırma engeli)
        if (membership is null)
            throw new EntityNotFoundException("Workspace", workspaceId);

        // Görebiliyor ama yönetemiyor: 403
        if (membership.Role != MembershipRoles.Admin)
            throw new ForbiddenException("INSUFFICIENT_PERMISSIONS",
                "Bu işlem için workspace Admin yetkisi gerekiyor.");
    }

    // ─── Project ──────────────────────────────────────────────────────────

    public async Task<bool> CanAccessProjectAsync(Guid userId, Guid projectId, CancellationToken ct = default)
    {
        var project = await _uow.Repository<ProjectEntity>().GetByIdAsync(projectId, ct);
        if (project is null) return false;

        var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return false;

        if (IsAdminOrOwner(user)) return true;

        // Workspace Admin de tüm projelere erişebilir
        var wsMembership = await _uow.Workspaces.GetMembershipAsync(project.WorkspaceId, userId, ct);
        if (wsMembership?.Role == MembershipRoles.Admin) return true;

        // Workspace üyesi olup olmadığını kontrol et
        if (wsMembership is null) return false;

        // Workspace Member/Viewer ise project membership'e de bak
        return await _uow.Projects.IsMemberAsync(projectId, userId, ct);
    }

    public async Task<bool> CanManageProjectAsync(Guid userId, Guid projectId, CancellationToken ct = default)
    {
        var project = await _uow.Repository<ProjectEntity>().GetByIdAsync(projectId, ct);
        if (project is null) return false;

        var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return false;

        if (IsAdminOrOwner(user)) return true;

        var wsMembership = await _uow.Workspaces.GetMembershipAsync(project.WorkspaceId, userId, ct);
        if (wsMembership?.Role == MembershipRoles.Admin) return true;

        var pmMembership = await _uow.Projects.GetMembershipAsync(projectId, userId, ct);
        return pmMembership?.Role == MembershipRoles.Admin;
    }

    public async Task EnsureCanAccessProjectAsync(Guid userId, Guid projectId, CancellationToken ct = default)
    {
        if (!await CanAccessProjectAsync(userId, projectId, ct))
            throw new EntityNotFoundException("Project", projectId);
    }

    public async Task EnsureCanManageProjectAsync(Guid userId, Guid projectId, CancellationToken ct = default)
    {
        var project = await _uow.Repository<ProjectEntity>().GetByIdAsync(projectId, ct);
        if (project is null) throw new EntityNotFoundException("Project", projectId);

        var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) throw new EntityNotFoundException("Project", projectId);

        if (IsAdminOrOwner(user)) return;

        var wsMembership = await _uow.Workspaces.GetMembershipAsync(project.WorkspaceId, userId, ct);
        if (wsMembership?.Role == MembershipRoles.Admin) return;

        // Project'i göremiyorsa 404
        if (wsMembership is null)
            throw new EntityNotFoundException("Project", projectId);

        var pmMembership = await _uow.Projects.GetMembershipAsync(projectId, userId, ct);

        if (pmMembership is null)
            throw new EntityNotFoundException("Project", projectId);

        if (pmMembership.Role != MembershipRoles.Admin)
            throw new ForbiddenException("INSUFFICIENT_PERMISSIONS",
                "Bu işlem için proje Admin yetkisi gerekiyor.");
    }

    // ─── Yardımcı ─────────────────────────────────────────────────────────

    private static bool IsAdminOrOwner(UserEntity user) =>
        user.TenantRole == TenantRoles.Owner || user.TenantRole == TenantRoles.Admin;
}
