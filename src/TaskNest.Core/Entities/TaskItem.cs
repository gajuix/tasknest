using TaskNest.Core.Enums;
using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>
/// Kanban kartı / iş öğesi. "TaskItem" olarak adlandırıldı — System.Threading.Tasks.Task ile çakışmayı önler.
/// ProjectId denormalize edilmiş: "My Tasks" ve proje filtreleme sorgularını hızlandırır.
/// </summary>
public class TaskItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ListId { get; set; }
    public Guid ProjectId { get; set; }
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public decimal Position { get; set; }
    public Guid? AssigneeUserId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Normal;
    public DateTime? DueDate { get; set; }
    public bool IsCompleted { get; set; } = false;
    public DateTime? CompletedAt { get; set; }
    public int EstimatedMinutes { get; set; } = 0;
    public string? ExternalUuid { get; set; }

    // Navigation
    public TaskNest.Core.Entities.List List { get; set; } = null!;
    public Project Project { get; set; } = null!;
    public User? AssigneeUser { get; set; }
    public User CreatedByUser { get; set; } = null!;
    public ICollection<Subtask> Subtasks { get; set; } = new List<Subtask>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
    public ICollection<TimeEntry> TimeEntries { get; set; } = new List<TimeEntry>();
    public ICollection<TaskLabel> TaskLabels { get; set; } = new List<TaskLabel>();
    public ICollection<TaskAssignee> TaskAssignees { get; set; } = new List<TaskAssignee>();
}
