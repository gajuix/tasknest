using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface IBoardRepository : IGenericRepository<Board>
{
    /// <summary>Board'u listler, task'lar, etiketler ve atanan kullanıcıyla birlikte getirir (kanban rendering).</summary>
    Task<Board?> GetWithListsAndTasksAsync(Guid id, CancellationToken ct = default);

    /// <summary>Proje içindeki max Board.Position (bottom insert için). Board yoksa null döner.</summary>
    Task<decimal?> GetMaxPositionByProjectAsync(Guid projectId, CancellationToken ct = default);

    /// <summary>Proje board'larını Position sırasıyla döner.</summary>
    Task<IReadOnlyList<Board>> GetByProjectOrderedAsync(Guid projectId, CancellationToken ct = default);
}
