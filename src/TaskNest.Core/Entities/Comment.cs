using TaskNest.Core.Interfaces;

namespace TaskNest.Core.Entities;

/// <summary>Görev üzerindeki yorum. @mention parsing service katmanında yapılır.</summary>
public class Comment : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid TaskItemId { get; set; }
    public Guid AuthorUserId { get; set; }
    public string Body { get; set; } = null!;
    public Guid? ReplyToCommentId { get; set; }
    public bool IsEdited { get; set; } = false;

    // Navigation
    public TaskItem TaskItem { get; set; } = null!;
    public User AuthorUser { get; set; } = null!;
    public Comment? ReplyToComment { get; set; }
}
