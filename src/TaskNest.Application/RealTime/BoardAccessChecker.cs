using TaskNest.Application.Authorization;
using TaskNest.Core.Interfaces;

namespace TaskNest.Application.RealTime;

/// <summary>
/// Board erişim kontrolü: Board → Project → WorkspaceAuthorizationService.CanAccessProject.
/// Tenant Owner/Admin her board'a erişebilir. Proje üyesi kendi board'larına erişebilir.
/// </summary>
public class BoardAccessChecker : IBoardAccessChecker
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;

    public BoardAccessChecker(IUnitOfWork uow, IWorkspaceAuthorizationService auth)
    {
        _uow = uow;
        _auth = auth;
    }

    public async Task<bool> CanUserAccessBoardAsync(
        Guid userId, Guid boardId, CancellationToken ct = default)
    {
        var board = await _uow.Boards.GetByIdAsync(boardId, ct);
        if (board is null) return false;

        return await _auth.CanAccessProjectAsync(userId, board.ProjectId, ct);
    }
}
