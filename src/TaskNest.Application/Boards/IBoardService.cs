using TaskNest.Application.DTOs.Board;

namespace TaskNest.Application.Boards;

public interface IBoardService
{
    Task<IReadOnlyList<BoardDto>> GetByProjectAsync(Guid userId, Guid projectId, CancellationToken ct = default);
    Task<BoardFullDto> GetFullAsync(Guid userId, Guid boardId, CancellationToken ct = default);
    Task<BoardDto> CreateAsync(Guid userId, CreateBoardDto dto, CancellationToken ct = default);
    Task<BoardDto> UpdateAsync(Guid userId, Guid boardId, UpdateBoardDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, Guid boardId, CancellationToken ct = default);
    Task<BoardDto> UpdatePositionAsync(Guid userId, Guid boardId, BoardPositionDto dto, CancellationToken ct = default);
}
