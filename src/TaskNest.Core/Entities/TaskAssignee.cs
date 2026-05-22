namespace TaskNest.Core.Entities;

/// <summary>Task → User çok-a-çok ilişkisi. Bir göreve birden fazla kullanıcı atanabilir.</summary>
public class TaskAssignee : BaseEntity
{
    public Guid TaskItemId { get; set; }
    public Guid UserId { get; set; }
    public Guid AssignedByUserId { get; set; }

    // Navigation
    public TaskItem TaskItem { get; set; } = null!;
    public User User { get; set; } = null!;
}
