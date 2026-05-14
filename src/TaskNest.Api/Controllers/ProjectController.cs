using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.DTOs.Project;
using TaskNest.Application.Project;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/projects")]
[Authorize]
public class ProjectController : ControllerBase
{
    private readonly IProjectService _projectService;
    private readonly ICurrentUser _currentUser;

    public ProjectController(IProjectService projectService, ICurrentUser currentUser)
    {
        _projectService = projectService;
        _currentUser = currentUser;
    }

    /// <summary>Erişilebilir proje listesi. workspaceId ve status ile filtrelenebilir.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? workspaceId,
        [FromQuery] string? status,
        CancellationToken ct)
    {
        var result = await _projectService.GetAllAsync(_currentUser.UserId, workspaceId, status, ct);
        return Ok(result);
    }

    /// <summary>Proje detayı (üyeler dahil).</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _projectService.GetByIdAsync(_currentUser.UserId, id, ct);
        return Ok(result);
    }

    /// <summary>Yeni proje oluştur. Oluşturan kişi otomatik Admin üye olur.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProjectDto dto, CancellationToken ct)
    {
        var result = await _projectService.CreateAsync(_currentUser.UserId, dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Proje bilgilerini güncelle (status dahil).</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProjectDto dto, CancellationToken ct)
    {
        var result = await _projectService.UpdateAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Projeyi sil. Açık görev varsa 422; ?force=true ile cascade soft-delete.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] bool force = false, CancellationToken ct = default)
    {
        await _projectService.DeleteAsync(_currentUser.UserId, id, force, ct);
        return NoContent();
    }

    /// <summary>Projeye üye ekle.</summary>
    [HttpPost("{id}/members")]
    public async Task<IActionResult> AddMember(Guid id, [FromBody] AddProjectMemberDto dto, CancellationToken ct)
    {
        var result = await _projectService.AddMemberAsync(_currentUser.UserId, id, dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Üye rolünü güncelle.</summary>
    [HttpPatch("{id}/members/{userId}")]
    public async Task<IActionResult> UpdateMemberRole(Guid id, Guid userId, [FromBody] UpdateProjectMemberRoleDto dto, CancellationToken ct)
    {
        var result = await _projectService.UpdateMemberRoleAsync(_currentUser.UserId, id, userId, dto, ct);
        return Ok(result);
    }

    /// <summary>Üyeyi çıkar. Açık görev varsa 422; son Admin koruması aktif.</summary>
    [HttpDelete("{id}/members/{userId}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId, CancellationToken ct)
    {
        await _projectService.RemoveMemberAsync(_currentUser.UserId, id, userId, ct);
        return NoContent();
    }
}
