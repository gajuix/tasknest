using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>Kullanıcının workspace üyeliği ve rolü.</summary>
public class WorkspaceMember : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "Member";

    // Navigation
    public Workspace Workspace { get; set; } = null!;
    public User User { get; set; } = null!;
}
