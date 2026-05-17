using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.Auth;
using TaskNest.Application.DTOs.User;
using TaskNest.Application.Users;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IAuthService _authService;
    private readonly ICurrentUser _currentUser;

    public UserController(
        IUserService userService,
        IAuthService authService,
        ICurrentUser currentUser)
    {
        _userService = userService;
        _authService = authService;
        _currentUser = currentUser;
    }

    /// <summary>Tenant üyelerini sayfalanmış döner. search/tenantRole/isActive filtreleri desteklenir.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] string? tenantRole = null,
        [FromQuery] bool? isActive = null,
        CancellationToken ct = default)
    {
        var result = await _userService.GetPagedAsync(
            _currentUser.UserId, page, pageSize, search, tenantRole, isActive, ct);
        return Ok(result);
    }

    /// <summary>Tenant üyesini getirir. Cross-tenant erişimde 404 döner.</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _userService.GetByIdAsync(_currentUser.UserId, id, ct);
        return Ok(result);
    }

    /// <summary>
    /// Takım üyesi davet eder. Owner veya Admin yapabilir.
    /// MVP: rawToken response'ta döner (Phase 3'te email entegrasyonu gelecek).
    /// </summary>
    [HttpPost("invite")]
    [Authorize(Roles = "Owner,Admin")]
    public async Task<IActionResult> Invite([FromBody] InviteUserDto dto, CancellationToken ct)
    {
        var result = await _authService.CreateInvitationAsync(dto, _currentUser.UserId, ct);
        return StatusCode(201, result);
    }

    /// <summary>Daveti yeniler: eski token revoke edilir, yeni token üretilir. Owner/Admin yapabilir.</summary>
    [HttpPost("invitations/{id}/resend")]
    [Authorize(Roles = "Owner,Admin")]
    public async Task<IActionResult> ResendInvitation(Guid id, CancellationToken ct)
    {
        var result = await _authService.ResendInvitationAsync(id, ct);
        return Ok(result);
    }

    /// <summary>Bekleyen daveti iptal eder. Owner/Admin yapabilir.</summary>
    [HttpDelete("invitations/{id}")]
    [Authorize(Roles = "Owner,Admin")]
    public async Task<IActionResult> CancelInvitation(Guid id, CancellationToken ct)
    {
        await _authService.CancelInvitationAsync(id, ct);
        return NoContent();
    }

    /// <summary>Kullanıcı bilgilerini günceller. Yalnızca Owner yapabilir.</summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Owner")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserDto dto, CancellationToken ct)
    {
        var result = await _userService.UpdateAsync(_currentUser.UserId, id, dto, ct);
        return Ok(result);
    }

    /// <summary>Kullanıcıyı soft-delete ile siler. Yalnızca Owner yapabilir.</summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Owner")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _userService.DeleteAsync(_currentUser.UserId, id, ct);
        return NoContent();
    }
}
