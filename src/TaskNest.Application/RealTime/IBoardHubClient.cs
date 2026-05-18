using TaskNest.Application.DTOs.Comment;
using TaskNest.Application.DTOs.List;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.RealTime.Events;

namespace TaskNest.Application.RealTime;

/// <summary>
/// BoardHub strongly-typed client interface.
/// Server → Client event'lerini tanımlar.
/// Hub generic parametresi: Hub&lt;IBoardHubClient&gt;
/// </summary>
public interface IBoardHubClient
{
    Task TaskCreated(TaskDto task);
    Task TaskUpdated(TaskDto task);
    Task TaskMoved(TaskMovedEvent ev);
    Task TaskDeleted(Guid taskId);
    Task ListCreated(ListDto list);
    Task ListUpdated(ListDto list);
    Task ListDeleted(Guid listId);
    Task ListsReordered(IReadOnlyList<Guid> orderedListIds);
    Task CommentAdded(CommentDto comment);
    Task UserJoinedBoard(BoardPresenceDto presence);
    Task UserLeftBoard(Guid userId);
}
