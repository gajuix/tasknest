using TaskNest.Application.DTOs.Project;

namespace TaskNest.Application.Project;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectDto>> GetAllAsync(Guid userId, Guid? workspaceId, string? status, CancellationToken ct = default);
    Task<ProjectDetailDto> GetByIdAsync(Guid userId, Guid projectId, CancellationToken ct = default);
    Task<ProjectDto> CreateAsync(Guid userId, CreateProjectDto dto, CancellationToken ct = default);
    Task<ProjectDto> UpdateAsync(Guid userId, Guid projectId, UpdateProjectDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, Guid projectId, bool force, CancellationToken ct = default);
    Task<ProjectMemberDto> AddMemberAsync(Guid userId, Guid projectId, AddProjectMemberDto dto, CancellationToken ct = default);
    Task<ProjectMemberDto> UpdateMemberRoleAsync(Guid userId, Guid projectId, Guid targetUserId, UpdateMemberRoleDto dto, CancellationToken ct = default);
    Task RemoveMemberAsync(Guid userId, Guid projectId, Guid targetUserId, CancellationToken ct = default);
}

/// <summary>UpdateMemberRole için</summary>
public record UpdateMemberRoleDto(string Role);
