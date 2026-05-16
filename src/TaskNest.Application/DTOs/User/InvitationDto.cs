namespace TaskNest.Application.DTOs.User;

public record InvitationDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string TenantRole,
    DateTime ExpiresAt,
    bool IsUsed,
    Guid TenantId,
    Guid InvitedByUserId);
