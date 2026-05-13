using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>
/// Board'daki kolon (örn. "To Do", "In Progress").
/// "List" C#'taki System.Collections.Generic.List ile çakışır — tam namespace kullanımına dikkat.
/// </summary>
public class List : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = null!;
    public string Color { get; set; } = "#94A3B8";
    public decimal Position { get; set; }
    public int? WipLimit { get; set; }

    // Navigation
    public Board Board { get; set; } = null!;
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}
