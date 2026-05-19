using Microsoft.Extensions.Logging;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Interfaces;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Application.BackgroundJobs;

public class TaskDueReminderService : ITaskDueReminderService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<TaskDueReminderService> _logger;

    public TaskDueReminderService(IUnitOfWork uow, ILogger<TaskDueReminderService> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    /// <summary>
    /// TenantProvider.TenantId null olduğunda EF global filter sadece IsDeleted kontrolü yapar;
    /// tüm tenant'lara ait görevler görünür — background job için doğru davranış.
    /// </summary>
    public async Task SendDueSoonRemindersAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var window = now.AddHours(24);

        var tasks = await _uow.Repository<TaskItemEntity>().FindAsync(
            t => !t.IsCompleted &&
                 t.AssigneeUserId.HasValue &&
                 t.DueDate.HasValue &&
                 t.DueDate >= now &&
                 t.DueDate <= window,
            ct);

        if (!tasks.Any()) return;

        foreach (var task in tasks)
        {
            var notification = new Notification
            {
                TenantId = task.TenantId,
                RecipientUserId = task.AssigneeUserId!.Value,
                Type = NotificationType.TaskDueSoon,
                Title = "Yaklaşan görev bitiş tarihi",
                Body = $"'{task.Title}' görevi 24 saat içinde bitiyor.",
                Link = $"/tasks/{task.Id}",
                RelatedTaskItemId = task.Id,
                RelatedProjectId = task.ProjectId,
            };
            await _uow.Repository<Notification>().AddAsync(notification, ct);
        }

        await _uow.SaveChangesAsync(ct);
        _logger.LogInformation("TaskDueReminder: {Count} 'due soon' bildirimi oluşturuldu.", tasks.Count);
    }

    public async Task SendOverdueRemindersAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var tasks = await _uow.Repository<TaskItemEntity>().FindAsync(
            t => !t.IsCompleted &&
                 t.AssigneeUserId.HasValue &&
                 t.DueDate.HasValue &&
                 t.DueDate < now,
            ct);

        if (!tasks.Any()) return;

        foreach (var task in tasks)
        {
            var notification = new Notification
            {
                TenantId = task.TenantId,
                RecipientUserId = task.AssigneeUserId!.Value,
                Type = NotificationType.TaskOverdue,
                Title = "Süresi geçmiş görev",
                Body = $"'{task.Title}' görevinin bitiş tarihi geçti.",
                Link = $"/tasks/{task.Id}",
                RelatedTaskItemId = task.Id,
                RelatedProjectId = task.ProjectId,
            };
            await _uow.Repository<Notification>().AddAsync(notification, ct);
        }

        await _uow.SaveChangesAsync(ct);
        _logger.LogInformation("TaskDueReminder: {Count} 'overdue' bildirimi oluşturuldu.", tasks.Count);
    }
}
