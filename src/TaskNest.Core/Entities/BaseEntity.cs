namespace TaskNest.Core.Entities;

/// <summary>Tüm entity'lerin türediği temel sınıf. Audit alanları ve soft-delete desteği sağlar.</summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
}
