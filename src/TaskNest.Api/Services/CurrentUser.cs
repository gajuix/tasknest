using System.Security.Claims;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Services;

/// <summary>
/// ICurrentUser'ın HTTP katmanı implementasyonu.
/// HttpContext.User'dan JWT claim'lerini okur.
/// Scoped lifetime ile DI'a kayıt edilir.
/// </summary>
public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public Guid UserId =>
        Guid.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User?.FindFirstValue("sub"), out var id) ? id : Guid.Empty;

    public Guid TenantId =>
        Guid.TryParse(User?.FindFirstValue("tenant_id"), out var id) ? id : Guid.Empty;

    public string TenantRole =>
        User?.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    public string Email =>
        User?.FindFirstValue(ClaimTypes.Email)
            ?? User?.FindFirstValue("email") ?? string.Empty;

    public bool IsAuthenticated =>
        User?.Identity?.IsAuthenticated == true;
}
