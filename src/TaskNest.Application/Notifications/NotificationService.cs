using AutoMapper;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Notification;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;

namespace TaskNest.Application.Notifications;

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _uow;
    private readonly IMapper _mapper;

    public NotificationService(IUnitOfWork uow, IMapper mapper)
    {
        _uow = uow;
        _mapper = mapper;
    }

    public async Task<PagedResultDto<NotificationDto>> GetPagedAsync(
        Guid userId, int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await _uow.Notifications.GetByUserPagedAsync(userId, page, pageSize, ct);
        var dtos = _mapper.Map<IReadOnlyList<NotificationDto>>(items);
        return new PagedResultDto<NotificationDto>(dtos, total, page, pageSize,
            (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<NotificationUnreadCountDto> GetUnreadCountAsync(
        Guid userId, CancellationToken ct = default)
    {
        var count = await _uow.Notifications.CountUnreadByUserAsync(userId, ct);
        return new NotificationUnreadCountDto(count);
    }

    public async Task MarkAsReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default)
    {
        var notification = await _uow.Repository<Notification>().GetByIdAsync(notificationId, ct)
            ?? throw new EntityNotFoundException("Notification", notificationId);

        if (notification.RecipientUserId != userId)
            throw new ForbiddenException("INSUFFICIENT_PERMISSIONS",
                "Bu bildirime erişim izniniz yok.");

        notification.IsRead = true;
        notification.ReadAt = DateTime.UtcNow;
        _uow.Repository<Notification>().Update(notification);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task MarkAllAsReadAsync(Guid userId, CancellationToken ct = default)
    {
        await _uow.Notifications.MarkAllAsReadAsync(userId, ct);
    }

    public async Task DeleteAsync(Guid userId, Guid notificationId, CancellationToken ct = default)
    {
        var notification = await _uow.Repository<Notification>().GetByIdAsync(notificationId, ct)
            ?? throw new EntityNotFoundException("Notification", notificationId);

        if (notification.RecipientUserId != userId)
            throw new ForbiddenException("INSUFFICIENT_PERMISSIONS",
                "Bu bildirime erişim izniniz yok.");

        _uow.Repository<Notification>().Remove(notification);
        await _uow.SaveChangesAsync(ct);
    }
}
