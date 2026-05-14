namespace TaskNest.Application.Auth.DTOs;

public record UserInfoDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string TenantRole,
    Guid TenantId,
    string TenantSlug,
    string TenantCompanyName,
    string AvatarUrl);
