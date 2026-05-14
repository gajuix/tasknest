using TaskNest.Application.Auth.DTOs;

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
}
