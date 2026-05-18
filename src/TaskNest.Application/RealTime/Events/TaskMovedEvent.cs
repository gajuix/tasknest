namespace TaskNest.Application.RealTime.Events;

/// <summary>TaskMoved SignalR event payload.</summary>
public record TaskMovedEvent(
    Guid TaskId,
    Guid FromListId,
    Guid ToListId,
    decimal NewPosition,
    Guid MovedByUserId,
    string MovedByUserName);
