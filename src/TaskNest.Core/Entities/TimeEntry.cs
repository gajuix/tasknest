using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>
/// Zaman takibi. EndedAt null ise zamanlayıcı hâlâ çalışıyor.
/// Kullanıcı başına maksimum bir çalışan zamanlayıcı olabilir.
/// </summary>
public class TimeEntry : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid TaskItemId { get; set; }
    public Guid UserId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int DurationSeconds { get; set; } = 0;
    public string? Note { get; set; }

    // Navigation
    public TaskItem TaskItem { get; set; } = null!;
    public User User { get; set; } = null!;
}
