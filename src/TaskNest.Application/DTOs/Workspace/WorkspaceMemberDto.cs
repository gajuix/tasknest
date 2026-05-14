namespace TaskNest.Application.DTOs.Workspace;

public record WorkspaceMemberDto(
    Guid MembershipId,
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string AvatarUrl,
    string Role);
