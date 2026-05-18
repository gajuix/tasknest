namespace TaskNest.Application.RealTime;

/// <summary>
/// SignalR hub'ın board erişim kontrolü için kullandığı interface.
/// Uygulama WorkspaceAuthorizationService mantığını yeniden kullanır.
/// </summary>
public interface IBoardAccessChecker
{
    Task<bool> CanUserAccessBoardAsync(Guid userId, Guid boardId, CancellationToken ct = default);
}
