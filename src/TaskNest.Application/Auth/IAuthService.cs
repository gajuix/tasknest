using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.DTOs.User;

namespace TaskNest.Application.Auth;

public interface IAuthService
{
    Task<RegisterTenantResultDto> RegisterTenantAsync(RegisterTenantDto dto, CancellationToken ct = default);
    Task<AuthResultDto> LoginAsync(LoginDto dto, CancellationToken ct = default);
    Task<AuthResultDto> RefreshTokenAsync(RefreshTokenDto dto, CancellationToken ct = default);
    Task LogoutAsync(Guid userId, CancellationToken ct = default);
    Task<UserInfoDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
    Task<InvitationDetailsDto> GetInvitationDetailsAsync(string token, CancellationToken ct = default);
    Task<AuthResultDto> AcceptInvitationAsync(AcceptInvitationDto dto, CancellationToken ct = default);

    /// <summary>Davet oluşturur. MVP'de email gönderilmez, rawToken response'a konur.</summary>
    Task<InvitationCreatedDto> CreateInvitationAsync(InviteUserDto dto, Guid invitedByUserId, CancellationToken ct = default);

    /// <summary>Eski daveti iptal edip yeni token üretir (resend senaryosu).</summary>
    Task<InvitationCreatedDto> ResendInvitationAsync(Guid invitationId, CancellationToken ct = default);

    /// <summary>Bekleyen daveti iptal eder (soft-delete).</summary>
    Task CancelInvitationAsync(Guid invitationId, CancellationToken ct = default);
}
