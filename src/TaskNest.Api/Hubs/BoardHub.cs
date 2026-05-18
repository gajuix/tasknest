using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TaskNest.Application.Common;
using TaskNest.Application.RealTime;
using TaskNest.Application.RealTime.Events;
using TaskNest.Core.Interfaces;
// Infrastructure ref: ITenantProvider somut sınıfını inject edemeyiz, interface kullanıyoruz

namespace TaskNest.Api.Hubs;

/// <summary>
/// Kanban board real-time hub'ı.
/// Client, JoinBoard(boardId) çağırarak board:{boardId} grubuna katılır.
/// Tüm board mutasyonları (Task/List/Comment) bu grup üzerinden yayınlanır.
/// JWT ile kimlik doğrulaması zorunlu.
/// </summary>
[Authorize]
public class BoardHub : Hub<IBoardHubClient>
{
    private readonly IBoardAccessChecker _accessChecker;
    private readonly IUnitOfWork _uow;
    private readonly ITenantProvider _tenantProvider;
    private readonly ILogger<BoardHub> _logger;

    public BoardHub(
        IBoardAccessChecker accessChecker,
        IUnitOfWork uow,
        ITenantProvider tenantProvider,
        ILogger<BoardHub> logger)
    {
        _accessChecker = accessChecker;
        _uow = uow;
        _tenantProvider = tenantProvider;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("BoardHub: User {UserId} connected ({ConnectionId})",
            GetCurrentUserId(), Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("BoardHub: User {UserId} disconnected ({ConnectionId})",
            GetCurrentUserId(), Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Board grubuna katıl. Erişim kontrolü yapılır.
    /// Başarılıysa UserJoinedBoard event'i tüm gruba gönderilir.
    /// </summary>
    public async Task JoinBoard(Guid boardId)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
            throw new HubException("Kimlik doğrulama gerekli.");

        // TenantResolutionMiddleware SignalR method'larında çalışmaz.
        // JWT'den tenant_id okunup TenantProvider'a set edilir; global query filter düzgün çalışır.
        SetTenantFromJwt();

        var canAccess = await _accessChecker.CanUserAccessBoardAsync(
            userId, boardId, Context.ConnectionAborted);

        if (!canAccess)
        {
            _logger.LogWarning("BoardHub: User {UserId} denied access to board {BoardId}", userId, boardId);
            throw new HubException("Bu board'a erişim izniniz yok.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, $"board:{boardId}");

        // Presence bilgisi (best effort — kullanıcı bulunamazsa minimal bilgi gönder)
        var user = await _uow.Users.GetByIdAsync(userId, Context.ConnectionAborted);
        var presence = new BoardPresenceDto(
            userId,
            user?.FirstName ?? string.Empty,
            user?.LastName ?? string.Empty,
            user != null ? (user.AvatarUrl ?? GravatarHelper.GetUrl(user.Email, 200)) : string.Empty,
            Context.ConnectionId);

        await Clients.Group($"board:{boardId}").UserJoinedBoard(presence);

        _logger.LogInformation("BoardHub: User {UserId} joined board {BoardId}", userId, boardId);
    }

    /// <summary>Board grubundan ayrıl.</summary>
    public async Task LeaveBoard(Guid boardId)
    {
        var userId = GetCurrentUserId();
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"board:{boardId}");
        await Clients.OthersInGroup($"board:{boardId}").UserLeftBoard(userId);

        _logger.LogInformation("BoardHub: User {UserId} left board {BoardId}", userId, boardId);
    }

    // ─── Yardımcı ─────────────────────────────────────────────────────────

    /// <summary>JWT'den tenant_id claim'ini okuyup TenantProvider'a set eder.</summary>
    private void SetTenantFromJwt()
    {
        var tenantIdClaim = Context.User?.FindFirst("tenant_id")?.Value;
        if (Guid.TryParse(tenantIdClaim, out var tenantId))
            _tenantProvider.SetTenant(tenantId);
    }

    private Guid GetCurrentUserId()
    {
        var sub = Context.User?.FindFirst("sub")?.Value;
        return Guid.TryParse(sub, out var id) ? id : Guid.Empty;
    }
}
