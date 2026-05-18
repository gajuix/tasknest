using TaskNest.Application.DTOs.TimeEntry;

namespace TaskNest.Application.TimeEntries;

public interface ITimeEntryService
{
    /// <summary>Timer başlatır. Aktif timer varsa otomatik durdurur.</summary>
    Task<TimeEntryDto> StartAsync(Guid userId, StartTimeEntryDto dto, CancellationToken ct = default);

    /// <summary>Timer durdurur. EndedAt ve DurationSeconds hesaplanır.</summary>
    Task<TimeEntryDto> StopAsync(Guid userId, Guid entryId, CancellationToken ct = default);

    /// <summary>Kullanıcının aktif timer'ını döner (varsa).</summary>
    Task<TimeEntryDto?> GetRunningAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Görev zaman kayıtları + toplam süre özeti.</summary>
    Task<TimeEntrySummaryDto> GetByTaskAsync(Guid userId, Guid taskId, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Zaman kaydını manuel düzenler (başlangıç/bitiş zamanı).</summary>
    Task<TimeEntryDto> UpdateAsync(Guid userId, Guid entryId, UpdateTimeEntryDto dto, CancellationToken ct = default);

    Task DeleteAsync(Guid userId, Guid entryId, CancellationToken ct = default);
}
