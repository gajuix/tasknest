using TaskNest.Application.BackgroundJobs;

namespace TaskNest.Api.BackgroundJobs;

/// <summary>Hangfire job wrapper'ı. İş mantığı ITaskDueReminderService'te.</summary>
public class TaskDueReminderJob
{
    private readonly ITaskDueReminderService _service;

    public TaskDueReminderJob(ITaskDueReminderService service) => _service = service;

    public async Task ExecuteAsync()
    {
        await _service.SendDueSoonRemindersAsync();
        await _service.SendOverdueRemindersAsync();
    }
}
