using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskNest.Application.Notifications;
using TaskNest.Core.Interfaces;

namespace TaskNest.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly ICurrentUser _currentUser;

    public NotificationController(INotificationService notificationService, ICurrentUser currentUser)
    {
        _notificationService = notificationService;
        _currentUser = currentUser;
    }

    /// <summary>Sayfalanmış bildirim listesi.</summary>
    [HttpGet]
    public async Task<IActionResult> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _notificationService.GetPagedAsync(
            _currentUser.UserId, page, pageSize, ct);
        return Ok(result);
    }

    /// <summary>Okunmamış bildirim sayısı.</summary>
    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken ct)
    {
        var result = await _notificationService.GetUnreadCountAsync(_currentUser.UserId, ct);
        return Ok(result);
    }

    /// <summary>Tek bildirimi okundu işaretler.</summary>
    [HttpPost("{id}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken ct)
    {
        await _notificationService.MarkAsReadAsync(_currentUser.UserId, id, ct);
        return NoContent();
    }

    /// <summary>Tüm bildirimleri okundu işaretler.</summary>
    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken ct)
    {
        await _notificationService.MarkAllAsReadAsync(_currentUser.UserId, ct);
        return NoContent();
    }

    /// <summary>Bildirimi siler.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _notificationService.DeleteAsync(_currentUser.UserId, id, ct);
        return NoContent();
    }
}
