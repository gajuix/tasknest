using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>Tenant içindeki mantıksal proje grubu (örn. "Engineering", "Marketing").</summary>
public class Workspace : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string Color { get; set; } = "#7C3AED";
    public Guid CreatedByUserId { get; set; }

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
    public ICollection<WorkspaceMember> Members { get; set; } = new List<WorkspaceMember>();
    public ICollection<Project> Projects { get; set; } = new List<Project>();
}
