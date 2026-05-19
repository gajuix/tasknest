namespace TaskNest.Application.BackgroundJobs;

/// <summary>Görev bitiş tarihi hatırlatıcısı. Günlük çalışır, tüm tenant'lar için bildirim oluşturur.</summary>
public interface ITaskDueReminderService
{
    Task SendDueSoonRemindersAsync(CancellationToken ct = default);
    Task SendOverdueRemindersAsync(CancellationToken ct = default);
}
