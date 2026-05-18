using TaskNest.Application.DTOs.Comment;
using TaskNest.Application.DTOs.List;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.RealTime.Events;

namespace TaskNest.Application.RealTime;

/// <summary>
/// Service katmanının SignalR event gönderme soyutlaması.
/// Implementation Api katmanında (IHubContext&lt;BoardHub&gt; gerektirir).
/// Best effort delivery — implementasyon hata yakalayıp log'lamalı.
/// </summary>
public interface IBoardEventBroadcaster
{
    Task BroadcastTaskCreatedAsync(Guid boardId, TaskDto task, CancellationToken ct = default);
    Task BroadcastTaskUpdatedAsync(Guid boardId, TaskDto task, CancellationToken ct = default);
    Task BroadcastTaskMovedAsync(Guid boardId, TaskMovedEvent ev, CancellationToken ct = default);
    Task BroadcastTaskDeletedAsync(Guid boardId, Guid taskId, CancellationToken ct = default);
    Task BroadcastListCreatedAsync(Guid boardId, ListDto list, CancellationToken ct = default);
    Task BroadcastListUpdatedAsync(Guid boardId, ListDto list, CancellationToken ct = default);
    Task BroadcastListDeletedAsync(Guid boardId, Guid listId, CancellationToken ct = default);
    Task BroadcastListsReorderedAsync(Guid boardId, IReadOnlyList<Guid> orderedListIds, CancellationToken ct = default);
    Task BroadcastCommentAddedAsync(Guid boardId, CommentDto comment, CancellationToken ct = default);
}
