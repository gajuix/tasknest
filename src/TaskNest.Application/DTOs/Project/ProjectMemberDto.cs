namespace TaskNest.Application.DTOs.Project;

public record ProjectMemberDto(
    Guid MembershipId,
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string AvatarUrl,
    string Role);
