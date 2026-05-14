# TaskNest — Entity Definitions

> Complete entity model. All entities live in `TaskNest.Core/Entities/`. EF Core configurations live in `TaskNest.Infrastructure/Data/Configurations/`.

---

## Base Types

### `BaseEntity` (abstract)
```csharp
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
}
```

### `ITenantScoped`
```csharp
public interface ITenantScoped
{
    Guid TenantId { get; set; }
}
```

---

## Entity: Tenant

**Tenant-scoped:** NO

```csharp
public class Tenant : BaseEntity
{
    public string CompanyName { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public TenantPlan Plan { get; set; } = TenantPlan.Free;
    public bool IsActive { get; set; } = true;
    public string TimeZone { get; set; } = "Europe/Istanbul";
    public DateTime? TrialEndsAt { get; set; }

    // Navigation
    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<Workspace> Workspaces { get; set; } = new List<Workspace>();
}

public enum TenantPlan
{
    Free = 0,
    Pro = 1,
    Business = 2
}
```

**Constraints:**
- `CompanyName`: max 200, required.
- `Slug`: max 50, required, regex `^[a-z0-9]+(?:-[a-z0-9]+)*$`, **UNIQUE** (filtered `IsDeleted=0`).
- `TimeZone`: max 50.

---

## Entity: User

**Tenant-scoped:** YES

```csharp
public class User : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? AvatarUrl { get; set; }     // Optional; defaults to gravatar
    public string TenantRole { get; set; } = "Member";  // Owner | Admin | Member
    public bool IsActive { get; set; } = true;
    public bool EmailNotificationsEnabled { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public ICollection<WorkspaceMember> WorkspaceMemberships { get; set; } = new List<WorkspaceMember>();
    public ICollection<ProjectMember> ProjectMemberships { get; set; } = new List<ProjectMember>();
    public ICollection<TaskItem> AssignedTasks { get; set; } = new List<TaskItem>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
```

**Constraints:**
- `Email`: max 200, required, **GLOBALLY UNIQUE** (filtered `IsDeleted=0`).
- `PasswordHash`: max 200, required.
- `FirstName`, `LastName`: max 100 each, required.
- `AvatarUrl`: max 500, optional.
- `TenantRole`: max 20, required, one of: Owner, Admin, Member.
- Index `(TenantId, IsActive)`.

**Business rules:**
- Tenant must always have at least one Owner.
- Username for mentions is derived as: lowercased "{FirstName}.{LastName}" with diacritics removed, or email prefix as fallback.

---

## Entity: Workspace

**Tenant-scoped:** YES

```csharp
public class Workspace : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string Color { get; set; } = "#7C3AED"; // hex
    public Guid CreatedByUserId { get; set; }

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
    public ICollection<WorkspaceMember> Members { get; set; } = new List<WorkspaceMember>();
    public ICollection<Project> Projects { get; set; } = new List<Project>();
}
```

**Constraints:**
- `Name`: max 100, required.
- `Description`: max 1000, optional.
- `Color`: max 7, regex `^#[0-9A-Fa-f]{6}$`.
- Index `(TenantId)`.

---

## Entity: WorkspaceMember

**Tenant-scoped:** YES

```csharp
public class WorkspaceMember : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "Member"; // Admin | Member | Viewer

    // Navigation
    public Workspace Workspace { get; set; } = null!;
    public User User { get; set; } = null!;
}
```

**Constraints:**
- `Role`: max 20, one of: Admin, Member, Viewer.
- Composite unique index `(WorkspaceId, UserId)` (filtered).

---

## Entity: Project

**Tenant-scoped:** YES

```csharp
public class Project : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid WorkspaceId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string Color { get; set; } = "#7C3AED";
    public string? Icon { get; set; }       // emoji or icon name
    public ProjectStatus Status { get; set; } = ProjectStatus.Active;
    public Guid CreatedByUserId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }

    // Navigation
    public Tenant Tenant { get; set; } = null!;
    public Workspace Workspace { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
    public ICollection<ProjectMember> Members { get; set; } = new List<ProjectMember>();
    public ICollection<Board> Boards { get; set; } = new List<Board>();
    public ICollection<Label> Labels { get; set; } = new List<Label>();
}

public enum ProjectStatus
{
    Active = 0,
    OnHold = 1,
    Completed = 2,
    Archived = 3
}
```

**Constraints:**
- `Name`: max 100, required.
- `Description`: max 2000, optional.
- `Color`: hex.
- `Icon`: max 50, optional.
- Index `(TenantId, WorkspaceId)`, `(TenantId, Status)`.

---

## Entity: ProjectMember

**Tenant-scoped:** YES

```csharp
public class ProjectMember : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProjectId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "Member"; // Admin | Member | Viewer

    public Project Project { get; set; } = null!;
    public User User { get; set; } = null!;
}
```

**Constraints:**
- Composite unique `(ProjectId, UserId)` (filtered).

---

## Entity: Board

**Tenant-scoped:** YES

```csharp
public class Board : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public decimal Position { get; set; }   // ordering within project
    public Guid CreatedByUserId { get; set; }

    public Tenant Tenant { get; set; } = null!;
    public Project Project { get; set; } = null!;
    public User CreatedByUser { get; set; } = null!;
    public ICollection<List> Lists { get; set; } = new List<List>();
}
```

**Constraints:**
- `Name`: max 100, required.
- `Description`: max 1000, optional.
- `Position`: decimal(18,6), required.
- Index `(TenantId, ProjectId, Position)`.

---

## Entity: List

**Tenant-scoped:** YES

```csharp
public class List : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid BoardId { get; set; }
    public string Name { get; set; } = null!;
    public string Color { get; set; } = "#94A3B8";
    public decimal Position { get; set; }
    public int? WipLimit { get; set; }      // Optional WIP limit (V1.5 enforcement; MVP only stored)

    public Board Board { get; set; } = null!;
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}
```

**Constraints:**
- `Name`: max 50, required.
- `Color`: hex.
- `Position`: decimal(18,6).
- `WipLimit`: int, optional, > 0 if provided.
- Index `(TenantId, BoardId, Position)`.

---

## Entity: TaskItem

**Tenant-scoped:** YES

```csharp
public class TaskItem : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ListId { get; set; }
    public Guid ProjectId { get; set; }     // denormalized for fast queries (My Tasks, etc.)
    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public decimal Position { get; set; }
    public Guid? AssigneeUserId { get; set; }
    public Guid CreatedByUserId { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Normal;
    public DateTime? DueDate { get; set; }
    public bool IsCompleted { get; set; } = false;
    public DateTime? CompletedAt { get; set; }
    public int EstimatedMinutes { get; set; } = 0;  // total time estimate
    public string? ExternalUuid { get; set; }       // For deeplinking, set on create

    public List List { get; set; } = null!;
    public Project Project { get; set; } = null!;
    public User? AssigneeUser { get; set; }
    public User CreatedByUser { get; set; } = null!;
    public ICollection<Subtask> Subtasks { get; set; } = new List<Subtask>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
    public ICollection<TimeEntry> TimeEntries { get; set; } = new List<TimeEntry>();
    public ICollection<TaskLabel> TaskLabels { get; set; } = new List<TaskLabel>();
}

public enum TaskPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3
}
```

**Constraints:**
- `Title`: max 300, required.
- `Description`: nvarchar(max), optional.
- `Position`: decimal(18,6).
- `ExternalUuid`: max 36, unique per tenant (for public deep links).
- Indexes:
  - `(TenantId, ListId, Position)` — board rendering
  - `(TenantId, AssigneeUserId, IsCompleted)` — My Tasks
  - `(TenantId, ProjectId, IsCompleted)` — project filtering
  - `(TenantId, DueDate)` — due-soon scanning

---

## Entity: Subtask

**Tenant-scoped:** YES

```csharp
public class Subtask : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid TaskItemId { get; set; }
    public string Title { get; set; } = null!;
    public decimal Position { get; set; }
    public bool IsCompleted { get; set; } = false;
    public DateTime? CompletedAt { get; set; }

    public TaskItem TaskItem { get; set; } = null!;
}
```

**Constraints:**
- `Title`: max 300, required.
- Index `(TenantId, TaskItemId, Position)`.

---

## Entity: Comment

**Tenant-scoped:** YES

```csharp
public class Comment : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid TaskItemId { get; set; }
    public Guid AuthorUserId { get; set; }
    public string Body { get; set; } = null!;    // nvarchar(max) — markdown allowed
    public Guid? ReplyToCommentId { get; set; }  // optional threading
    public bool IsEdited { get; set; } = false;

    public TaskItem TaskItem { get; set; } = null!;
    public User AuthorUser { get; set; } = null!;
    public Comment? ReplyToComment { get; set; }
}
```

**Constraints:**
- `Body`: nvarchar(max), required, min 1 char.
- Index `(TenantId, TaskItemId, CreatedAt)`.

---

## Entity: Attachment

**Tenant-scoped:** YES

```csharp
public class Attachment : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid TaskItemId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public string FileName { get; set; } = null!;
    public string ContentType { get; set; } = null!;
    public long SizeBytes { get; set; }
    public string BlobPath { get; set; } = null!;  // path in Azure Blob Storage
    public string? Thumbnail { get; set; }         // optional small image data URL or blob path

    public TaskItem TaskItem { get; set; } = null!;
    public User UploadedByUser { get; set; } = null!;
}
```

**Constraints:**
- `FileName`: max 255, required.
- `ContentType`: max 100, required.
- `BlobPath`: max 500, required.
- `Thumbnail`: max 500, optional.
- Index `(TenantId, TaskItemId)`.

---

## Entity: TimeEntry

**Tenant-scoped:** YES

```csharp
public class TimeEntry : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid TaskItemId { get; set; }
    public Guid UserId { get; set; }
    public DateTime StartedAt { get; set; }   // UTC
    public DateTime? EndedAt { get; set; }    // UTC, null if running
    public int DurationSeconds { get; set; } = 0; // computed on stop
    public string? Note { get; set; }

    public TaskItem TaskItem { get; set; } = null!;
    public User User { get; set; } = null!;
}
```

**Constraints:**
- `Note`: max 500, optional.
- Index `(TenantId, UserId, EndedAt)` — find user's running timer (where EndedAt IS NULL)
- Index `(TenantId, TaskItemId)` — task total time.

**Business rules:**
- Only ONE running timer per user (EndedAt = null). Starting new auto-stops existing.

---

## Entity: Label

**Tenant-scoped:** YES

```csharp
public class Label : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = null!;
    public string Color { get; set; } = "#94A3B8";

    public Project Project { get; set; } = null!;
    public ICollection<TaskLabel> TaskLabels { get; set; } = new List<TaskLabel>();
}
```

**Constraints:**
- `Name`: max 50, required.
- Unique `(ProjectId, Name)` filtered.

---

## Entity: TaskLabel (join)

**Tenant-scoped:** YES

```csharp
public class TaskLabel : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid TaskItemId { get; set; }
    public Guid LabelId { get; set; }

    public TaskItem TaskItem { get; set; } = null!;
    public Label Label { get; set; } = null!;
}
```

**Constraints:**
- Composite unique `(TaskItemId, LabelId)`.

---

## Entity: Notification

**Tenant-scoped:** YES

```csharp
public class Notification : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid RecipientUserId { get; set; }
    public Guid? ActorUserId { get; set; }     // who caused this (mentioned, assigned)
    public NotificationType Type { get; set; }
    public string Title { get; set; } = null!;
    public string Body { get; set; } = null!;
    public string? Link { get; set; }          // app-internal link to entity
    public Guid? RelatedTaskItemId { get; set; }
    public Guid? RelatedProjectId { get; set; }
    public bool IsRead { get; set; } = false;
    public DateTime? ReadAt { get; set; }

    public User RecipientUser { get; set; } = null!;
    public User? ActorUser { get; set; }
}

public enum NotificationType
{
    Mention = 0,
    Assigned = 1,
    Unassigned = 2,
    TaskDueSoon = 3,
    TaskOverdue = 4,
    CommentReply = 5,
    AddedToProject = 6,
    AddedToWorkspace = 7
}
```

**Constraints:**
- `Title`: max 200, required.
- `Body`: max 1000, required.
- `Link`: max 500, optional.
- Index `(TenantId, RecipientUserId, IsRead, CreatedAt)` — unread badge query.

---

## Entity: ActivityLog

**Tenant-scoped:** YES

```csharp
public class ActivityLog : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ActorUserId { get; set; }
    public ActivityAction Action { get; set; }
    public string EntityType { get; set; } = null!;   // "Task", "Comment", "Member", "Project"
    public Guid EntityId { get; set; }
    public Guid? ContextProjectId { get; set; }       // for project-scoped activity feed
    public Guid? ContextWorkspaceId { get; set; }
    public string? MetadataJson { get; set; }         // serialized JSON of relevant data

    public User ActorUser { get; set; } = null!;
}

public enum ActivityAction
{
    Created = 0,
    Updated = 1,
    Deleted = 2,
    Moved = 3,
    Assigned = 4,
    Unassigned = 5,
    Completed = 6,
    Reopened = 7,
    CommentAdded = 8,
    CommentDeleted = 9,
    MemberAdded = 10,
    MemberRemoved = 11,
    RoleChanged = 12,
    LabelAdded = 13,
    LabelRemoved = 14
}
```

**Constraints:**
- `EntityType`: max 50, required.
- `MetadataJson`: nvarchar(max), optional.
- Index `(TenantId, ContextProjectId, CreatedAt DESC)` — project feed.
- Index `(TenantId, ActorUserId, CreatedAt DESC)` — user's activity.

---

## Entity: RefreshToken

**Tenant-scoped:** YES (by User)

```csharp
public class RefreshToken : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevocationReason { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    public User User { get; set; } = null!;
}
```

**Constraints:**
- `TokenHash`: max 64 (SHA256 hex), required, **UNIQUE**.
- `RevocationReason`: max 50.
- `ReplacedByTokenHash`: max 64.
- Index `(UserId, RevokedAt)`.

---

## Entity: InvitationToken

**Tenant-scoped:** NO

```csharp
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

    public Tenant Tenant { get; set; } = null!;
    public User InvitedByUser { get; set; } = null!;
}
```

**Constraints:**
- `TokenHash`: max 64, **UNIQUE**.
- `Email`, `FirstName`, `LastName`: standard.
- `TenantRole`: max 20, one of Admin/Member (NOT Owner).
- Index `(Email, IsUsed)`.

---

## Relationships Summary

```
Tenant 1───<N User
Tenant 1───<N Workspace ───<N Project ───<N Board ───<N List ───<N TaskItem
                          └──<N Label              ╔════<N Subtask
                                                   ╠════<N Comment ───?── Comment (reply)
                                                   ╠════<N Attachment
                                                   ╠════<N TimeEntry
                                                   ╚════<N TaskLabel >───1 Label

User 1───<N WorkspaceMember N>───1 Workspace
User 1───<N ProjectMember   N>───1 Project
User 1───<N TaskItem (as AssigneeUser)
User 1───<N Comment (as AuthorUser)
User 1───<N TimeEntry
User 1───<N Notification (as RecipientUser)
User 1───<N ActivityLog (as ActorUser)
User 1───<N RefreshToken
```

---

## EF Core Configuration Notes

Same pattern as Randevulu:

1. Each entity → separate `IEntityTypeConfiguration<T>` class.
2. `RandevuluDbContext.OnModelCreating` applies all configs via `ApplyConfigurationsFromAssembly`.
3. Global query filter applies to:
   - Tenant-scoped entities: combined `!IsDeleted && (TenantId == null || TenantId == _provider.TenantId)`
   - Non-tenant-scoped entities: `!IsDeleted` only
4. SaveChangesAsync override:
   - On Added: set CreatedAt; auto-fill TenantId from provider if entity is `ITenantScoped` and TenantId is empty.
   - On Modified: set UpdatedAt.
   - On Deleted: convert to soft-delete (IsDeleted=true, DeletedAt=now) UNLESS `_context.HardDeleteIds` contains the entity ID.
5. `HardRemove` pattern: add ID to a `HashSet<Guid> HardDeleteIds` on DbContext.

ForeignKey cascade default: **Restrict**. Exceptions where cascade is acceptable:
- `User → RefreshToken`: cascade (when user deleted, tokens are gone)
- `TaskItem → Subtask`: cascade
- `TaskItem → TaskLabel`: cascade
- `TaskItem → TimeEntry`: cascade (or restrict if you want to keep historical time; MVP: cascade)
- `Comment → Comment (reply)`: restrict (don't cascade delete replies)
