namespace TaskNest.Core.Entities;

/// <summary>
/// Bekleyen takım daveti. Tenant-scoped DEĞİLDİR çünkü kullanıcı henüz tenant'a katılmamıştır.
/// TenantId referans olarak tutulur ancak ITenantScoped implemente edilmez.
/// </summary>
public class InvitationToken : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid InvitedByUserId { get; set; }
    public string TokenHash { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string TenantRole { get; set; } = "Member";
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; } = false;
    public DateTime? UsedAt { get; set; }

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public User InvitedByUser { get; set; } = null!;
}
