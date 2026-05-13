using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>Projenin kanban görünümü (örn. "Sprint 3"). Decimal Position ile proje içinde sıralanır.</summary>
public class Board : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public decimal Position { get; set; }
    public Guid CreatedByUserId { get; set; }

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public Project Project { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
    public ICollection<TaskNest.Core.Entities.List> Lists { get; set; } = new List<TaskNest.Core.Entities.List>();
}
