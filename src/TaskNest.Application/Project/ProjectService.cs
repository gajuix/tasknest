using AutoMapper;
using TaskNest.Application.Activity;
using TaskNest.Application.Authorization;
using TaskNest.Application.DTOs.Project;
using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using BoardEntity = TaskNest.Core.Entities.Board;
using ListEntity = TaskNest.Core.Entities.List;
using ProjectEntity = TaskNest.Core.Entities.Project;
using ProjectMemberEntity = TaskNest.Core.Entities.ProjectMember;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;
using UserEntity = TaskNest.Core.Entities.User;
using WorkspaceEntity = TaskNest.Core.Entities.Workspace;

namespace TaskNest.Application.Project;

public class ProjectService : IProjectService
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IMapper _mapper;
    private readonly IActivityLogger _activityLogger;

    public ProjectService(IUnitOfWork uow, IWorkspaceAuthorizationService auth, IMapper mapper,
        IActivityLogger activityLogger)
    {
        _uow = uow;
        _auth = auth;
        _mapper = mapper;
        _activityLogger = activityLogger;
    }

    public async Task<IReadOnlyList<ProjectDto>> GetAllAsync(Guid userId, Guid? workspaceId, string? status, CancellationToken ct = default)
    {
        var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new EntityNotFoundException("User", userId);

        IReadOnlyList<ProjectEntity> projects;
        var isAdminOrOwner = user.TenantRole == TenantRoles.Owner || user.TenantRole == TenantRoles.Admin;

        if (workspaceId.HasValue)
        {
            await _auth.EnsureCanAccessWorkspaceAsync(userId, workspaceId.Value, ct);
            projects = await _uow.Projects.GetByWorkspaceAsync(workspaceId.Value, ct);
        }
        else
        {
            // Tüm erişilebilir projeler
            projects = await _uow.Repository<ProjectEntity>().GetAllAsync(ct);
            if (!isAdminOrOwner)
            {
                // Sadece erişim hakkı olanları filtrele
                var accessible = new List<Core.Entities.Project>();
                foreach (var p in projects)
                {
                    if (await _auth.CanAccessProjectAsync(userId, p.Id, ct))
                        accessible.Add(p);
                }
                projects = accessible;
            }
        }

        // Durum filtresi
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ProjectStatus>(status, out var statusEnum))
            projects = projects.Where(p => p.Status == statusEnum).ToList();

        // Task sayıları
        var result = new List<ProjectDto>();
        foreach (var project in projects)
        {
            var (total, completed) = await _uow.Tasks.GetCountsByProjectAsync(project.Id, ct);
            var myRole = await ResolveUserRoleAsync(userId, project, isAdminOrOwner, ct);
            var dto = _mapper.Map<ProjectDto>(project);
            result.Add(dto with { TaskCount = total, CompletedTaskCount = completed, MyRole = myRole });
        }
        return result;
    }

    public async Task<ProjectDetailDto> GetByIdAsync(Guid userId, Guid projectId, CancellationToken ct = default)
    {
        await _auth.EnsureCanAccessProjectAsync(userId, projectId, ct);

        var project = await _uow.Projects.GetWithMembersAsync(projectId, ct)
            ?? throw new EntityNotFoundException("Project", projectId);

        return _mapper.Map<ProjectDetailDto>(project);
    }

    public async Task<ProjectDto> CreateAsync(Guid userId, CreateProjectDto dto, CancellationToken ct = default)
    {
        await _auth.EnsureCanAccessWorkspaceAsync(userId, dto.WorkspaceId, ct);

        if (dto.StartDate.HasValue && dto.EndDate.HasValue && dto.EndDate < dto.StartDate)
            throw new Core.Exceptions.ValidationException(new Dictionary<string, string[]>
            {
                ["endDate"] = ["Bitiş tarihi başlangıç tarihinden önce olamaz."]
            });

        var project = new ProjectEntity
        {
            WorkspaceId = dto.WorkspaceId,
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            Color = dto.Color,
            Icon = dto.Icon,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            CreatedByUserId = userId,
        };
        await _uow.Repository<Core.Entities.Project>().AddAsync(project, ct);

        // Oluşturan kişi otomatik Admin üye
        var member = new ProjectMember
        {
            ProjectId = project.Id,
            UserId = userId,
            Role = MembershipRoles.Admin,
        };
        await _uow.Repository<ProjectMember>().AddAsync(member, ct);
        await _activityLogger.LogAsync(userId, ActivityAction.Created, "Project", project.Id,
            project.Id, ct: ct);
        await _uow.SaveChangesAsync(ct);

        // Workspace bilgisi için yeniden yükle
        var workspace = await _uow.Repository<WorkspaceEntity>().GetByIdAsync(dto.WorkspaceId, ct);
        project.Workspace = workspace!;

        var result = _mapper.Map<ProjectDto>(project);
        return result with { TaskCount = 0, CompletedTaskCount = 0, MyRole = MembershipRoles.Admin };
    }

    public async Task<ProjectDto> UpdateAsync(Guid userId, Guid projectId, UpdateProjectDto dto, CancellationToken ct = default)
    {
        await _auth.EnsureCanManageProjectAsync(userId, projectId, ct);

        var project = await _uow.Projects.GetByIdAsync(projectId, ct)
            ?? throw new EntityNotFoundException("Project", projectId);

        if (!Enum.TryParse<ProjectStatus>(dto.Status, out var statusEnum))
            throw new Core.Exceptions.ValidationException(new Dictionary<string, string[]>
            {
                ["status"] = [$"Geçersiz durum: {dto.Status}"]
            });

        if (dto.StartDate.HasValue && dto.EndDate.HasValue && dto.EndDate < dto.StartDate)
            throw new Core.Exceptions.ValidationException(new Dictionary<string, string[]>
            {
                ["endDate"] = ["Bitiş tarihi başlangıç tarihinden önce olamaz."]
            });

        project.Name = dto.Name.Trim();
        project.Description = dto.Description?.Trim();
        project.Color = dto.Color;
        project.Icon = dto.Icon;
        project.Status = statusEnum;
        project.StartDate = dto.StartDate;
        project.EndDate = dto.EndDate;

        _uow.Repository<Core.Entities.Project>().Update(project);
        await _activityLogger.LogAsync(userId, ActivityAction.Updated, "Project", project.Id,
            project.Id, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var workspace = await _uow.Repository<WorkspaceEntity>().GetByIdAsync(project.WorkspaceId, ct);
        project.Workspace = workspace!;

        var (total, completed) = await _uow.Tasks.GetCountsByProjectAsync(projectId, ct);
        var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct);
        var isAdminOrOwner = user?.TenantRole == TenantRoles.Owner || user?.TenantRole == TenantRoles.Admin;
        var myRole = await ResolveUserRoleAsync(userId, project, isAdminOrOwner, ct);

        var result = _mapper.Map<ProjectDto>(project);
        return result with { TaskCount = total, CompletedTaskCount = completed, MyRole = myRole };
    }

    public async Task DeleteAsync(Guid userId, Guid projectId, bool force, CancellationToken ct = default)
    {
        await _auth.EnsureCanManageProjectAsync(userId, projectId, ct);

        var project = await _uow.Projects.GetByIdAsync(projectId, ct)
            ?? throw new EntityNotFoundException("Project", projectId);

        var hasOpenTasks = await _uow.Projects.HasOpenTasksAsync(projectId, ct);
        if (hasOpenTasks && !force)
            throw new BusinessRuleException("PROJECT_HAS_OPEN_TASKS",
                "Projede açık görevler var. Silmek için ?force=true parametresini kullanın.");

        if (hasOpenTasks)
            await CascadeDeleteProjectContentAsync(projectId, ct);

        _uow.Repository<ProjectEntity>().Remove(project);
        await _activityLogger.LogAsync(userId, ActivityAction.Deleted, "Project", projectId,
            projectId, ct: ct);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<ProjectMemberDto> AddMemberAsync(Guid userId, Guid projectId, AddProjectMemberDto dto, CancellationToken ct = default)
    {
        await _auth.EnsureCanManageProjectAsync(userId, projectId, ct);

        var targetUser = await _uow.Users.GetByIdAsync(dto.UserId, ct)
            ?? throw new EntityNotFoundException("User", dto.UserId);

        var existing = await _uow.Projects.GetMembershipAsync(projectId, dto.UserId, ct);
        if (existing is not null)
            throw new ConflictException("ALREADY_MEMBER", "Kullanıcı zaten bu projenin üyesi.");

        var member = new ProjectMember
        {
            ProjectId = projectId,
            UserId = dto.UserId,
            Role = dto.Role,
        };
        member.User = targetUser;
        await _uow.Repository<ProjectMember>().AddAsync(member, ct);
        await _activityLogger.LogAsync(userId, ActivityAction.MemberAdded, "Project", projectId,
            projectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        return _mapper.Map<ProjectMemberDto>(member);
    }

    public async Task<ProjectMemberDto> UpdateMemberRoleAsync(Guid userId, Guid projectId, Guid targetUserId, UpdateProjectMemberRoleDto dto, CancellationToken ct = default)
    {
        await _auth.EnsureCanManageProjectAsync(userId, projectId, ct);

        var membership = await _uow.Projects.GetMembershipAsync(projectId, targetUserId, ct)
            ?? throw new EntityNotFoundException("ProjectMember", targetUserId);

        membership.Role = dto.Role;
        _uow.Repository<ProjectMember>().Update(membership);
        await _activityLogger.LogAsync(userId, ActivityAction.RoleChanged, "Project", projectId,
            projectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var targetUser = await _uow.Users.GetByIdAsync(targetUserId, ct);
        membership.User = targetUser!;
        return _mapper.Map<ProjectMemberDto>(membership);
    }

    public async Task RemoveMemberAsync(Guid userId, Guid projectId, Guid targetUserId, CancellationToken ct = default)
    {
        await _auth.EnsureCanManageProjectAsync(userId, projectId, ct);

        var membership = await _uow.Projects.GetMembershipAsync(projectId, targetUserId, ct)
            ?? throw new EntityNotFoundException("ProjectMember", targetUserId);

        // Son Admin koruması
        if (membership.Role == MembershipRoles.Admin)
        {
            var adminCount = await _uow.Projects.GetAdminCountAsync(projectId, ct);
            if (adminCount <= 1)
                throw new BusinessRuleException("CANNOT_DEMOTE_LAST_ADMIN",
                    "Projenin son Admin'i kaldırılamaz.");
        }

        // Açık görev kontrolü
        var hasOpenTasks = await _uow.Repository<TaskItemEntity>()
            .AnyAsync(t => t.ProjectId == projectId && t.AssigneeUserId == targetUserId && !t.IsCompleted, ct);
        if (hasOpenTasks)
            throw new BusinessRuleException("USER_HAS_OPEN_TASKS",
                "Kullanıcının açık görevleri var. Önce görevleri başka birine atayın.");

        _uow.Repository<ProjectMember>().Remove(membership);
        await _activityLogger.LogAsync(userId, ActivityAction.MemberRemoved, "Project", projectId,
            projectId, ct: ct);
        await _uow.SaveChangesAsync(ct);
    }

    // ─── Yardımcı metodlar ────────────────────────────────────────────────

    private async Task CascadeDeleteProjectContentAsync(Guid projectId, CancellationToken ct)
    {
        var boards = await _uow.Repository<BoardEntity>()
            .FindAsync(b => b.ProjectId == projectId, ct);

        foreach (var board in boards)
        {
            var lists = await _uow.Repository<ListEntity>()
                .FindAsync(l => l.BoardId == board.Id, ct);

            foreach (var list in lists)
            {
                var tasks = await _uow.Repository<TaskItemEntity>()
                    .FindAsync(t => t.ListId == list.Id, ct);

                foreach (var task in tasks)
                    _uow.Repository<TaskItem>().Remove(task);

                _uow.Repository<Core.Entities.List>().Remove(list);
            }
            _uow.Repository<Board>().Remove(board);
        }
    }

    private async Task<string> ResolveUserRoleAsync(Guid userId, ProjectEntity project, bool isAdminOrOwner, CancellationToken ct)
    {
        if (isAdminOrOwner)
        {
            var user = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct);
            return user?.TenantRole == TenantRoles.Owner ? TenantRoles.Owner : TenantRoles.Admin;
        }
        var wsMembership = await _uow.Workspaces.GetMembershipAsync(project.WorkspaceId, userId, ct);
        if (wsMembership?.Role == MembershipRoles.Admin) return MembershipRoles.Admin;
        var pmMembership = await _uow.Projects.GetMembershipAsync(project.Id, userId, ct);
        return pmMembership?.Role ?? MembershipRoles.Member;
    }
}
