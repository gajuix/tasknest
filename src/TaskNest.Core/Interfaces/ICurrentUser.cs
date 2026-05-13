namespace TaskNest.Core.Interfaces;

/// <summary>
/// Mevcut authenticated kullanıcının claim bilgileri.
/// Interface Core'da; implementation Api/Services/CurrentUser.cs'de HttpContext'ten okur.
/// </summary>
public interface ICurrentUser
{
    Guid UserId { get; }
    Guid TenantId { get; }
    string TenantRole { get; }
    string Email { get; }
    bool IsAuthenticated { get; }
}
