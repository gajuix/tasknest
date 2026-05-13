using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface IBoardRepository : IGenericRepository<Board>
{
    /// <summary>Board'u listler ve görevlerle birlikte getirir (kanban rendering için).</summary>
    Task<Board?> GetWithListsAndTasksAsync(Guid id, CancellationToken ct = default);
}
