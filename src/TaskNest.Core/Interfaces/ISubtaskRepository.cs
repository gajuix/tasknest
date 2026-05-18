using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface ISubtaskRepository : IGenericRepository<Subtask>
{
    Task<IReadOnlyList<Subtask>> GetByTaskOrderedAsync(Guid taskId, CancellationToken ct = default);
    Task<decimal?> GetMaxPositionInTaskAsync(Guid taskId, CancellationToken ct = default);
}
