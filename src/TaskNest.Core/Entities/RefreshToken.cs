using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>JWT yenileme token'ı. Hash'i DB'de saklanır; ham değer yalnızca istemciye gönderilir.</summary>
public class RefreshToken : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevocationReason { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    // Navigation
    public User User { get; set; } = null!;
}
