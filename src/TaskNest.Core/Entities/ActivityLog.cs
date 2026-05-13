using TaskNest.Core.Enums;
using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>Denetim izi. Tüm mutasyonlar için bir satır oluşturulur (Phase 3'te servis entegrasyonu).</summary>
public class ActivityLog : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ActorUserId { get; set; }
    public ActivityAction Action { get; set; }
    public string EntityType { get; set; } = null!;
    public Guid EntityId { get; set; }
    public Guid? ContextProjectId { get; set; }
    public Guid? ContextWorkspaceId { get; set; }
    public string? MetadataJson { get; set; }

    // Navigation
    public User ActorUser { get; set; } = null!;
}
