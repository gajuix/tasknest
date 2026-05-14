namespace TaskNest.Application.Auth.DTOs;

/// <summary>Login ve register-tenant endpoint'lerinin ortak yanıt şekli.</summary>
public record AuthResultDto(
    UserInfoDto User,
    string AccessToken,
    string RefreshToken);

/// <summary>register-tenant'ın extended yanıtı — tenant bilgisini de içerir.</summary>
public record RegisterTenantResultDto(
    TenantDto Tenant,
    UserInfoDto User,
    string AccessToken,
    string RefreshToken);
