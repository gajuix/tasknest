namespace TaskNest.Application.DTOs.User;

public record InviteUserDto(
    string Email,
    string FirstName,
    string LastName,
    string TenantRole);
