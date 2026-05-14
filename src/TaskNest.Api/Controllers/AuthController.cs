using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.Auth;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUser _currentUser;

    public AuthController(IAuthService authService, ICurrentUser currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    /// <summary>Yeni tenant kaydı. Tek transaction'da tenant + owner + sample data oluşturur.</summary>
    [HttpPost("register-tenant")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterTenant(
        [FromBody] RegisterTenantDto dto, CancellationToken ct)
    {
        var result = await _authService.RegisterTenantAsync(dto, ct);
        return StatusCode(201, result);
    }

    /// <summary>Kullanıcı girişi. Access + refresh token çifti döner.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(
        [FromBody] LoginDto dto, CancellationToken ct)
    {
        var result = await _authService.LoginAsync(dto, ct);
        return Ok(result);
    }

    /// <summary>Access token yenileme. Refresh token rotasyonu yapılır.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenDto dto, CancellationToken ct)
    {
        var result = await _authService.RefreshTokenAsync(dto, ct);
        return Ok(result);
    }

    /// <summary>Çıkış. Kullanıcının tüm refresh token'ları iptal edilir.</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await _authService.LogoutAsync(_currentUser.UserId, ct);
        return NoContent();
    }

    /// <summary>Mevcut kullanıcı bilgileri.</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var result = await _authService.GetCurrentUserAsync(_currentUser.UserId, ct);
        return Ok(result);
    }

    /// <summary>Davet token detayları — şifre oluşturma formunu doldurmak için.</summary>
    [HttpGet("invitation/{token}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetInvitationDetails(string token, CancellationToken ct)
    {
        var result = await _authService.GetInvitationDetailsAsync(token, ct);
        return Ok(result);
    }

    /// <summary>Daveti kabul et ve kullanıcı oluştur.</summary>
    [HttpPost("accept-invitation")]
    [AllowAnonymous]
    public async Task<IActionResult> AcceptInvitation(
        [FromBody] AcceptInvitationDto dto, CancellationToken ct)
    {
        var result = await _authService.AcceptInvitationAsync(dto, ct);
        return StatusCode(201, result);
    }
}
