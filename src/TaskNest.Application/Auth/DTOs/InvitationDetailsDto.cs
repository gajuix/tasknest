namespace TaskNest.Application.Auth.DTOs;

public record InvitationDetailsDto(
    string Email,
    string FirstName,
    string LastName,
    string TenantRole,
    string TenantCompanyName,
    DateTime ExpiresAt);
