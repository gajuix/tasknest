using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface ITimeEntryRepository : IGenericRepository<TimeEntry>
{
    /// <summary>Kullanıcının çalışan (EndedAt IS NULL) timer'ını döner.</summary>
    Task<TimeEntry?> GetRunningByUserAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Görev zaman kayıtlarını sayfalanmış döner + toplam süre.</summary>
    Task<(IReadOnlyList<TimeEntry> Entries, int TotalCount, int TotalSeconds)> GetByTaskPagedAsync(
        Guid taskId, int page, int pageSize, CancellationToken ct = default);

    Task<int> GetTotalSecondsByTaskAsync(Guid taskId, CancellationToken ct = default);
}
