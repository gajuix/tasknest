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

    /// <summary>Proje bazında toplam ve tamamlanan görev sayısını döner.</summary>
    Task<(int Total, int Completed)> GetCountsByProjectAsync(Guid projectId, CancellationToken ct = default);

    /// <summary>Görev detayını tüm ilişkili entity'lerle getirir (List dahil → BoardId için).</summary>
    Task<TaskItem?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);

    /// <summary>Listedeki max Position (sona ekleme için). Boşsa null.</summary>
    Task<decimal?> GetMaxPositionInListAsync(Guid listId, CancellationToken ct = default);

    /// <summary>Listedeki min Position (başa ekleme için). Boşsa null.</summary>
    Task<decimal?> GetFirstPositionInListAsync(Guid listId, CancellationToken ct = default);

    /// <summary>
    /// Move için: afterTaskId'nin ve ondan sonraki task'ın position'larını döner.
    /// Hareket eden task exclude edilir. Tuple: (afterTaskPos, nextTaskPos?).
    /// </summary>
    Task<(decimal AfterPos, decimal? NextPos)> GetNeighborPositionsAfterAsync(
        Guid listId, Guid afterTaskId, Guid movingTaskId, CancellationToken ct = default);

    /// <summary>
    /// Move için: beforeTaskId'nin ve ondan önceki task'ın position'larını döner.
    /// Tuple: (prevTaskPos?, beforeTaskPos).
    /// </summary>
    Task<(decimal? PrevPos, decimal BeforePos)> GetNeighborPositionsBeforeAsync(
        Guid listId, Guid beforeTaskId, Guid movingTaskId, CancellationToken ct = default);

    /// <summary>Kullanıcıya atanmış görevleri sayfalanmış döner.</summary>
    Task<(IReadOnlyList<TaskItem> Tasks, int TotalCount)> GetMyTasksPagedAsync(
        Guid userId, string status, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Metin + filtre bazlı görev arama.</summary>
    Task<(IReadOnlyList<TaskItem> Tasks, int TotalCount)> SearchAsync(
        string? query, Guid? projectId, Guid? assigneeUserId, string? priority,
        Guid? labelId, DateTime? dueBefore, DateTime? dueAfter,
        int page, int pageSize, CancellationToken ct = default);
}
