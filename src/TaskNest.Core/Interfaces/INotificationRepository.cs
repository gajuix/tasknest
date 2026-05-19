using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface INotificationRepository : IGenericRepository<Notification>
{
    Task<IReadOnlyList<Notification>> GetUnreadByUserAsync(Guid userId, CancellationToken ct = default);
    Task MarkAllAsReadAsync(Guid userId, CancellationToken ct = default);
    Task<(IReadOnlyList<Notification> Items, int TotalCount)> GetByUserPagedAsync(
        Guid userId, int page, int pageSize, CancellationToken ct = default);
    Task<int> CountUnreadByUserAsync(Guid userId, CancellationToken ct = default);
}
