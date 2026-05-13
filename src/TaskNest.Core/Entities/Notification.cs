using TaskNest.Core.Enums;
using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>Uygulama içi bildirim (mention, görev atama vb.).</summary>
public class Notification : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid RecipientUserId { get; set; }
    public Guid? ActorUserId { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = null!;
    public string Body { get; set; } = null!;
    public string? Link { get; set; }
    public Guid? RelatedTaskItemId { get; set; }
    public Guid? RelatedProjectId { get; set; }
    public bool IsRead { get; set; } = false;
    public DateTime? ReadAt { get; set; }

    // Navigation
    public User RecipientUser { get; set; } = null!;
    public User? ActorUser { get; set; }
}
