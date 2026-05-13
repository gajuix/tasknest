using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>Göreve eklenen dosya. Gerçek içerik Azure Blob Storage'da saklanır.</summary>
public class Attachment : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid TaskItemId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public string FileName { get; set; } = null!;
    public string ContentType { get; set; } = null!;
    public long SizeBytes { get; set; }
    public string BlobPath { get; set; } = null!;
    public string? Thumbnail { get; set; }

    // Navigation
    public TaskItem TaskItem { get; set; } = null!;
    public User UploadedByUser { get; set; } = null!;
}
