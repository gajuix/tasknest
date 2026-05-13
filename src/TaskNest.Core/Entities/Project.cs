using TaskNest.Core.Enums;
using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>Workspace altındaki üst düzey iş konteyneri (örn. "Q1 Product Launch").</summary>
public class Project : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string Color { get; set; } = "#7C3AED";
    public string? Icon { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;
    public Guid CreatedByUserId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public Workspace Workspace { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
    public ICollection<ProjectMember> Members { get; set; } = new List<ProjectMember>();
    public ICollection<Board> Boards { get; set; } = new List<Board>();
    public ICollection<Label> Labels { get; set; } = new List<Label>();
}
