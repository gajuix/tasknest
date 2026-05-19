using AutoMapper;
using TaskNest.Application.Activity;
using TaskNest.Application.Authorization;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using BoardEntity = TaskNest.Core.Entities.Board;
using ListEntity = TaskNest.Core.Entities.List;
using ProjectEntity = TaskNest.Core.Entities.Project;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;
using UserEntity = TaskNest.Core.Entities.User;
using WorkspaceEntity = TaskNest.Core.Entities.Workspace;
using WorkspaceMemberEntity = TaskNest.Core.Entities.WorkspaceMember;

namespace TaskNest.Application.Workspace;

public class WorkspaceService : IWorkspaceService
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IMapper _mapper;
    private readonly IActivityLogger _activityLogger;

    public WorkspaceService(IUnitOfWork uow, IWorkspaceAuthorizationService auth, IMapper mapper,
        IActivityLogger activityLogger)
    {
        _uow = uow;
        _auth = auth;
        _mapper = mapper;
        _activityLogger = activityLogger;
    }

    public async Task<IReadOnlyList<WorkspaceDto>> GetAllAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new EntityNotFoundException("User", userId);

        var isAdminOrOwner = user.TenantRole == TenantRoles.Owner || user.TenantRole == TenantRoles.Admin;
        var workspaces = await _uow.Workspaces.GetVisibleToUserAsync(userId, isAdminOrOwner, ct);

        return workspaces.Select(w =>
        {
            var membership = w.Members.FirstOrDefault(m => m.UserId == userId && !m.IsDeleted);
            var myRole = user.TenantRole == TenantRoles.Owner ? TenantRoles.Owner
                       : user.TenantRole == TenantRoles.Admin ? TenantRoles.Admin
                       : membership?.Role ?? MembershipRoles.Member;

            var dto = _mapper.Map<WorkspaceDto>(w);
            return dto with { MyRole = myRole };
        }).ToList();
    }

    public async Task<WorkspaceDetailDto> GetByIdAsync(Guid userId, Guid workspaceId, CancellationToken ct = default)
    {
        await _auth.EnsureCanAccessWorkspaceAsync(userId, workspaceId, ct);

        var workspace = await _uow.Workspaces.GetWithMembersAsync(workspaceId, ct)
            ?? throw new EntityNotFoundException("Workspace", workspaceId);

        return _mapper.Map<WorkspaceDetailDto>(workspace);
    }

    public async Task<WorkspaceDto> CreateAsync(Guid userId, CreateWorkspaceDto dto, CancellationToken ct = default)
    {
        var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new EntityNotFoundException("User", userId);

        // Tenant Admin veya Owner değilse 403
        if (user.TenantRole != TenantRoles.Owner && user.TenantRole != TenantRoles.Admin)
            throw new ForbiddenException("INSUFFICIENT_PERMISSIONS", "Workspace oluşturmak için Admin yetkisi gerekiyor.");

        var workspace = new WorkspaceEntity
        {
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            Color = dto.Color,
            CreatedByUserId = userId,
        };
        await _uow.Repository<WorkspaceEntity>().AddAsync(workspace, ct);

        // Oluşturan kişi otomatik Admin üye
        var member = new WorkspaceMember
        {
            WorkspaceId = workspace.Id,
            UserId = userId,
            Role = MembershipRoles.Admin,
        };
        await _uow.Repository<WorkspaceMemberEntity>().AddAsync(member, ct);
        await _activityLogger.LogAsync(userId, ActivityAction.Created, "Workspace", workspace.Id,
            contextWorkspaceId: workspace.Id, ct: ct);
        await _uow.SaveChangesAsync(ct);

        // EF Core change tracker navigation fixup'ı otomatik halleder;
        // manüel Add yapılırsa çift sayılır — yapmıyoruz
        var result = _mapper.Map<WorkspaceDto>(workspace);
        // MemberCount=1 (sadece creator), MyRole=Admin
        return result with { MyRole = MembershipRoles.Admin, MemberCount = 1 };
    }

    public async Task<WorkspaceDto> UpdateAsync(Guid userId, Guid workspaceId, UpdateWorkspaceDto dto, CancellationToken ct = default)
    {
        await _auth.EnsureCanManageWorkspaceAsync(userId, workspaceId, ct);

        var workspace = await _uow.Workspaces.GetByIdAsync(workspaceId, ct)
            ?? throw new EntityNotFoundException("Workspace", workspaceId);

        workspace.Name = dto.Name.Trim();
        workspace.Description = dto.Description?.Trim();
        workspace.Color = dto.Color;

        _uow.Repository<WorkspaceEntity>().Update(workspace);
        await _activityLogger.LogAsync(userId, ActivityAction.Updated, "Workspace", workspace.Id,
            contextWorkspaceId: workspace.Id, ct: ct);
        await _uow.SaveChangesAsync(ct);

        // Güncel navigation verisiyle DTO üret
        var refreshed = await _uow.Workspaces.GetWithMembersAsync(workspaceId, ct) ?? workspace;
        var result = _mapper.Map<WorkspaceDto>(refreshed);
        var userRole = await ResolveUserRoleAsync(userId, workspaceId, ct);
        return result with { MyRole = userRole };
    }

    public async Task DeleteAsync(Guid userId, Guid workspaceId, bool force, CancellationToken ct = default)
    {
        await _auth.EnsureCanManageWorkspaceAsync(userId, workspaceId, ct);

        var workspace = await _uow.Workspaces.GetByIdAsync(workspaceId, ct)
            ?? throw new EntityNotFoundException("Workspace", workspaceId);

        var hasActiveProjects = await _uow.Repository<ProjectEntity>()
            .AnyAsync(p => p.WorkspaceId == workspaceId, ct);

        if (hasActiveProjects && !force)
            throw new BusinessRuleException("WORKSPACE_HAS_ACTIVE_PROJECTS",
                "Workspace'te aktif projeler var. Silmek için ?force=true parametresini kullanın.");

        if (hasActiveProjects)
            await CascadeDeleteWorkspaceContentAsync(workspaceId, ct);

        _uow.Repository<WorkspaceEntity>().Remove(workspace);
        await _activityLogger.LogAsync(userId, ActivityAction.Deleted, "Workspace", workspace.Id,
            contextWorkspaceId: workspaceId, ct: ct);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<WorkspaceMemberDto> AddMemberAsync(Guid userId, Guid workspaceId, AddWorkspaceMemberDto dto, CancellationToken ct = default)
    {
        await _auth.EnsureCanManageWorkspaceAsync(userId, workspaceId, ct);

        // Hedef kullanıcı bu tenant'a ait mi?
        var targetUser = await _uow.Users.GetByIdAsync(dto.UserId, ct)
            ?? throw new EntityNotFoundException("User", dto.UserId);

        var existing = await _uow.Workspaces.GetMembershipAsync(workspaceId, dto.UserId, ct);
        if (existing is not null)
            throw new ConflictException("ALREADY_MEMBER", "Kullanıcı zaten bu workspace'in üyesi.");

        var member = new WorkspaceMember
        {
            WorkspaceId = workspaceId,
            UserId = dto.UserId,
            Role = dto.Role,
        };
        member.User = targetUser;
        await _uow.Repository<WorkspaceMember>().AddAsync(member, ct);
        await _activityLogger.LogAsync(userId, ActivityAction.MemberAdded, "Workspace", workspaceId,
            contextWorkspaceId: workspaceId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        return _mapper.Map<WorkspaceMemberDto>(member);
    }

    public async Task<WorkspaceMemberDto> UpdateMemberRoleAsync(Guid userId, Guid workspaceId, Guid targetUserId, UpdateMemberRoleDto dto, CancellationToken ct = default)
    {
        await _auth.EnsureCanManageWorkspaceAsync(userId, workspaceId, ct);

        var membership = await _uow.Workspaces.GetMembershipAsync(workspaceId, targetUserId, ct)
            ?? throw new EntityNotFoundException("WorkspaceMember", targetUserId);

        membership.Role = dto.Role;
        _uow.Repository<WorkspaceMember>().Update(membership);
        await _activityLogger.LogAsync(userId, ActivityAction.RoleChanged, "Workspace", workspaceId,
            contextWorkspaceId: workspaceId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var targetUser = await _uow.Users.GetByIdAsync(targetUserId, ct);
        membership.User = targetUser!;
        return _mapper.Map<WorkspaceMemberDto>(membership);
    }

    public async Task RemoveMemberAsync(Guid userId, Guid workspaceId, Guid targetUserId, CancellationToken ct = default)
    {
        await _auth.EnsureCanManageWorkspaceAsync(userId, workspaceId, ct);

        var membership = await _uow.Workspaces.GetMembershipAsync(workspaceId, targetUserId, ct)
            ?? throw new EntityNotFoundException("WorkspaceMember", targetUserId);

        // Son Admin koruması
        if (membership.Role == MembershipRoles.Admin)
        {
            var adminCount = await _uow.Workspaces.GetAdminCountAsync(workspaceId, ct);
            if (adminCount <= 1)
                throw new BusinessRuleException("CANNOT_REMOVE_LAST_ADMIN",
                    "Workspace'in son Admin'i kaldırılamaz. Önce başka bir üyeyi Admin yapın.");
        }

        _uow.Repository<WorkspaceMember>().Remove(membership);
        await _activityLogger.LogAsync(userId, ActivityAction.MemberRemoved, "Workspace", workspaceId,
            contextWorkspaceId: workspaceId, ct: ct);
        await _uow.SaveChangesAsync(ct);
    }

    // ─── Yardımcı metodlar ────────────────────────────────────────────────

    private async Task CascadeDeleteWorkspaceContentAsync(Guid workspaceId, CancellationToken ct)
    {
        var projects = await _uow.Repository<ProjectEntity>()
            .FindAsync(p => p.WorkspaceId == workspaceId, ct);

        foreach (var project in projects)
        {
            await CascadeDeleteProjectContentAsync(project.Id, ct);
            _uow.Repository<ProjectEntity>().Remove(project);
        }
    }

    private async Task CascadeDeleteProjectContentAsync(Guid projectId, CancellationToken ct)
    {
        var boards = await _uow.Repository<BoardEntity>()
            .FindAsync(b => b.ProjectId == projectId, ct);

        foreach (var board in boards)
        {
            await CascadeDeleteBoardContentAsync(board.Id, ct);
            _uow.Repository<BoardEntity>().Remove(board);
        }
    }

    private async Task CascadeDeleteBoardContentAsync(Guid boardId, CancellationToken ct)
    {
        var lists = await _uow.Repository<ListEntity>()
            .FindAsync(l => l.BoardId == boardId, ct);

        foreach (var list in lists)
        {
            var tasks = await _uow.Repository<TaskItemEntity>()
                .FindAsync(t => t.ListId == list.Id, ct);

            foreach (var task in tasks)
                _uow.Repository<TaskItemEntity>().Remove(task);

            _uow.Repository<ListEntity>().Remove(list);
        }
    }

    private async Task<string> ResolveUserRoleAsync(Guid userId, Guid workspaceId, CancellationToken ct)
    {
        var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user?.TenantRole == TenantRoles.Owner) return TenantRoles.Owner;
        if (user?.TenantRole == TenantRoles.Admin) return TenantRoles.Admin;
        var membership = await _uow.Workspaces.GetMembershipAsync(workspaceId, userId, ct);
        return membership?.Role ?? MembershipRoles.Member;
    }
}
