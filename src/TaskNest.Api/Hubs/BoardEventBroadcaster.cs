using Microsoft.AspNetCore.SignalR;
using TaskNest.Application.DTOs.Comment;
using TaskNest.Application.DTOs.List;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.RealTime;
using TaskNest.Application.RealTime.Events;

namespace TaskNest.Api.Hubs;

/// <summary>
/// IBoardEventBroadcaster implementasyonu.
/// Api katmanında yaşar çünkü IHubContext&lt;BoardHub&gt; BoardHub tipini gerektirir.
/// Tüm broadcast çağrıları best effort: hata loglanır ama exception fırlatılmaz.
/// </summary>
public class BoardEventBroadcaster : IBoardEventBroadcaster
{
    private readonly IHubContext<BoardHub, IBoardHubClient> _hub;
    private readonly ILogger<BoardEventBroadcaster> _logger;

    public BoardEventBroadcaster(
        IHubContext<BoardHub, IBoardHubClient> hub,
        ILogger<BoardEventBroadcaster> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public async Task BroadcastTaskCreatedAsync(Guid boardId, TaskDto task, CancellationToken ct = default)
    {
        try { await _hub.Clients.Group($"board:{boardId}").TaskCreated(task); }
        catch (Exception ex) { _logger.LogWarning(ex, "TaskCreated broadcast failed board:{BoardId}", boardId); }
    }

    public async Task BroadcastTaskUpdatedAsync(Guid boardId, TaskDto task, CancellationToken ct = default)
    {
        try { await _hub.Clients.Group($"board:{boardId}").TaskUpdated(task); }
        catch (Exception ex) { _logger.LogWarning(ex, "TaskUpdated broadcast failed board:{BoardId}", boardId); }
    }

    public async Task BroadcastTaskMovedAsync(Guid boardId, TaskMovedEvent ev, CancellationToken ct = default)
    {
        try { await _hub.Clients.Group($"board:{boardId}").TaskMoved(ev); }
        catch (Exception ex) { _logger.LogWarning(ex, "TaskMoved broadcast failed board:{BoardId}", boardId); }
    }

    public async Task BroadcastTaskDeletedAsync(Guid boardId, Guid taskId, CancellationToken ct = default)
    {
        try { await _hub.Clients.Group($"board:{boardId}").TaskDeleted(taskId); }
        catch (Exception ex) { _logger.LogWarning(ex, "TaskDeleted broadcast failed board:{BoardId}", boardId); }
    }

    public async Task BroadcastListCreatedAsync(Guid boardId, ListDto list, CancellationToken ct = default)
    {
        try { await _hub.Clients.Group($"board:{boardId}").ListCreated(list); }
        catch (Exception ex) { _logger.LogWarning(ex, "ListCreated broadcast failed board:{BoardId}", boardId); }
    }

    public async Task BroadcastListUpdatedAsync(Guid boardId, ListDto list, CancellationToken ct = default)
    {
        try { await _hub.Clients.Group($"board:{boardId}").ListUpdated(list); }
        catch (Exception ex) { _logger.LogWarning(ex, "ListUpdated broadcast failed board:{BoardId}", boardId); }
    }

    public async Task BroadcastListDeletedAsync(Guid boardId, Guid listId, CancellationToken ct = default)
    {
        try { await _hub.Clients.Group($"board:{boardId}").ListDeleted(listId); }
        catch (Exception ex) { _logger.LogWarning(ex, "ListDeleted broadcast failed board:{BoardId}", boardId); }
    }

    public async Task BroadcastListsReorderedAsync(
        Guid boardId, IReadOnlyList<Guid> orderedListIds, CancellationToken ct = default)
    {
        try { await _hub.Clients.Group($"board:{boardId}").ListsReordered(orderedListIds); }
        catch (Exception ex) { _logger.LogWarning(ex, "ListsReordered broadcast failed board:{BoardId}", boardId); }
    }

    public async Task BroadcastCommentAddedAsync(Guid boardId, CommentDto comment, CancellationToken ct = default)
    {
        try { await _hub.Clients.Group($"board:{boardId}").CommentAdded(comment); }
        catch (Exception ex) { _logger.LogWarning(ex, "CommentAdded broadcast failed board:{BoardId}", boardId); }
    }
}
