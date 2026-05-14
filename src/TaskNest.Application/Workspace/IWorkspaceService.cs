using TaskNest.Application.DTOs.Workspace;

namespace TaskNest.Application.Workspace;

public interface IWorkspaceService
{
    Task<IReadOnlyList<WorkspaceDto>> GetAllAsync(Guid userId, CancellationToken ct = default);
    Task<WorkspaceDetailDto> GetByIdAsync(Guid userId, Guid workspaceId, CancellationToken ct = default);
    Task<WorkspaceDto> CreateAsync(Guid userId, CreateWorkspaceDto dto, CancellationToken ct = default);
    Task<WorkspaceDto> UpdateAsync(Guid userId, Guid workspaceId, UpdateWorkspaceDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, Guid workspaceId, bool force, CancellationToken ct = default);
    Task<WorkspaceMemberDto> AddMemberAsync(Guid userId, Guid workspaceId, AddWorkspaceMemberDto dto, CancellationToken ct = default);
    Task<WorkspaceMemberDto> UpdateMemberRoleAsync(Guid userId, Guid workspaceId, Guid targetUserId, UpdateMemberRoleDto dto, CancellationToken ct = default);
    Task RemoveMemberAsync(Guid userId, Guid workspaceId, Guid targetUserId, CancellationToken ct = default);
}
