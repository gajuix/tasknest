using ListEntity = TaskNest.Core.Entities.List;

namespace TaskNest.Core.Interfaces;

public interface IListRepository : IGenericRepository<ListEntity>
{
    /// <summary>Board'daki listeleri Position sırasına göre döner.</summary>
    Task<IReadOnlyList<ListEntity>> GetByBoardOrderedAsync(Guid boardId, CancellationToken ct = default);

    /// <summary>Board içindeki max Position değeri (bottom insert için). Liste yoksa null.</summary>
    Task<decimal?> GetMaxPositionByBoardAsync(Guid boardId, CancellationToken ct = default);

    /// <summary>Board içindeki min Position değeri (top insert için). Liste yoksa null.</summary>
    Task<decimal?> GetFirstPositionByBoardAsync(Guid boardId, CancellationToken ct = default);
}
