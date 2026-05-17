using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Application.Workspace;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
[Authorize]
public class WorkspaceController : ControllerBase
{
    private readonly IWorkspaceService _workspaceService;
    private readonly ICurrentUser _currentUser;

    public WorkspaceController(IWorkspaceService workspaceService, ICurrentUser currentUser)
    {
        _workspaceService = workspaceService;
        _currentUser = currentUser;
    }

    /// <summary>Kullanıcının görebildiği workspace listesi.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var result = await _workspaceService.GetAllAsync(_currentUser.UserId, ct);
        return Ok(result);
    }

    /// <summary>Workspace detayı (üyeler dahil).</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _workspaceService.GetByIdAsync(_currentUser.UserId, id, ct);
        return Ok(result);
    }

    /// <summary>Yeni workspace oluştur. Owner veya Admin yapabilir; oluşturan kişi otomatik Admin üye olur.</summary>
    [HttpPost]
    [Authorize(Roles = "Owner,Admin")]
    public async Task<IActionResult> Create([FromBody] CreateWorkspaceDto dto, CancellationToken ct)
    {
        var result = await _workspaceService.CreateAsync(_currentUser.UserId, dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Workspace bilgilerini güncelle.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateWorkspaceDto dto, CancellationToken ct)
    {
        var result = await _workspaceService.UpdateAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Workspace sil. Aktif proje varsa 422; ?force=true ile cascade soft-delete.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] bool force = false, CancellationToken ct = default)
    {
        await _workspaceService.DeleteAsync(_currentUser.UserId, id, force, ct);
        return NoContent();
    }

    /// <summary>Workspace'e üye ekle.</summary>
    [HttpPost("{id}/members")]
    public async Task<IActionResult> AddMember(Guid id, [FromBody] AddWorkspaceMemberDto dto, CancellationToken ct)
    {
        var result = await _workspaceService.AddMemberAsync(_currentUser.UserId, id, dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Üye rolünü güncelle.</summary>
    [HttpPatch("{id}/members/{userId}")]
    public async Task<IActionResult> UpdateMemberRole(Guid id, Guid userId, [FromBody] UpdateMemberRoleDto dto, CancellationToken ct)
    {
        var result = await _workspaceService.UpdateMemberRoleAsync(_currentUser.UserId, id, userId, dto, ct);
        return Ok(result);
    }

    /// <summary>Üyeyi çıkar. Son Admin koruması aktif.</summary>
    [HttpDelete("{id}/members/{userId}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId, CancellationToken ct)
    {
        await _workspaceService.RemoveMemberAsync(_currentUser.UserId, id, userId, ct);
        return NoContent();
    }
}
