using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>Görev altındaki checklist öğesi. Position ile sıralanır.</summary>
public class Subtask : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid TaskItemId { get; set; }
    public string Title { get; set; } = null!;
    public decimal Position { get; set; }
    public bool IsCompleted { get; set; } = false;
    public DateTime? CompletedAt { get; set; }

    // Navigation
    public TaskItem TaskItem { get; set; } = null!;
}
