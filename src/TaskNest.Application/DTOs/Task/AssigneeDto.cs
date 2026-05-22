namespace TaskNest.Application.DTOs.Task;

/// <summary>Göreve atanmış kullanıcı özeti.</summary>
public record AssigneeDto(
    Guid UserId,
    string FirstName,
    string LastName,
    string AvatarUrl);
