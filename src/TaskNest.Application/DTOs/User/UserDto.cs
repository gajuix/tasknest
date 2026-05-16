namespace TaskNest.Application.DTOs.User;

public record UserDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string TenantRole,
    bool IsActive,
    string AvatarUrl,
    DateTime? LastLoginAt);
