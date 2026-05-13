using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>Proje kapsamlı etiket. Görevlere TaskLabel join tablosu aracılığıyla eklenir.</summary>
public class Label : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = null!;
    public string Color { get; set; } = "#94A3B8";

    // Navigation
    public Project Project { get; set; } = null!;
    public ICollection<TaskLabel> TaskLabels { get; set; } = new List<TaskLabel>();
}
