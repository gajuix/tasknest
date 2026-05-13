using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>Kullanıcının proje üyeliği ve rolü.</summary>
public class ProjectMember : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "Member";

    // Navigation
    public Project Project { get; set; } = null!;
    public User User { get; set; } = null!;
}
