using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface ITaskRepository : IGenericRepository<TaskItem>
{
    /// <summary>Bir list'teki tüm görevleri position sırasına göre getirir.</summary>
    Task<IReadOnlyList<TaskItem>> GetByListAsync(Guid listId, CancellationToken ct = default);

    /// <summary>Görev detayını ilişkili entity'lerle birlikte getirir (subtask, label, assignee).</summary>
    Task<TaskItem?> GetWithDetailsAsync(Guid id, CancellationToken ct = default);

    /// <summary>Listedeki görevlerin pozisyonlarını 100-200-300 şeklinde yeniden numaralandırır.</summary>
    Task ReorderInListAsync(Guid listId, CancellationToken ct = default);
}
