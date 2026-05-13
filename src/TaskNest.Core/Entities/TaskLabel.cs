using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>TaskItem–Label çoka-çok ilişki tablosu.</summary>
public class TaskLabel : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid TaskItemId { get; set; }
    public Guid LabelId { get; set; }

    // Navigation
    public TaskItem TaskItem { get; set; } = null!;
    public Label Label { get; set; } = null!;
}
