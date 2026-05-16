namespace TaskNest.Application.DTOs.User;

/// <summary>
/// POST /api/users/invite yanıtı.
/// rawToken: Phase 2 MVP'de dev convenience için. Phase 3'te email ile gönderilir, response'tan çıkarılır.
/// </summary>
public record InvitationCreatedDto(
    Guid InvitationId,
    string Email,
    DateTime ExpiresAt,
    string RawToken);
