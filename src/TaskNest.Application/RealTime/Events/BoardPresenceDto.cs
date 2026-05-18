namespace TaskNest.Application.RealTime.Events;

/// <summary>UserJoinedBoard event payload — board'u kimin izlediğini gösterir.</summary>
public record BoardPresenceDto(
    Guid UserId,
    string FirstName,
    string LastName,
    string AvatarUrl,
    string ConnectionId);
