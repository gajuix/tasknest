namespace TaskNest.Application.DTOs.User;

public record UpdateUserDto(
    string FirstName,
    string LastName,
    string TenantRole,
    bool IsActive);
