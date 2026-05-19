using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Notification;

namespace TaskNest.Application.Notifications;

public interface INotificationService
{
    Task<PagedResultDto<NotificationDto>> GetPagedAsync(
        Guid userId, int page, int pageSize, CancellationToken ct = default);

    Task<NotificationUnreadCountDto> GetUnreadCountAsync(Guid userId, CancellationToken ct = default);

    Task MarkAsReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default);

    Task MarkAllAsReadAsync(Guid userId, CancellationToken ct = default);

    Task DeleteAsync(Guid userId, Guid notificationId, CancellationToken ct = default);
}
