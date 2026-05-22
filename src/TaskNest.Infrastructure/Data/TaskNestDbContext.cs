using System.Reflection;
using Microsoft.EntityFrameworkCore;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using ListEntity = TaskNest.Core.Entities.List;

namespace TaskNest.Infrastructure.Data;

/// <summary>
/// TaskNest ana DbContext'i.
/// - Tüm entity konfigürasyonları ApplyConfigurationsFromAssembly ile yüklenir.
/// - Global query filter'lar OnModelCreating sonunda tek bir geçişte uygulanır (HasQueryFilter tek-çağrı kuralı).
/// - SaveChangesAsync: audit alanları, soft-delete ve HardDeleteIds marker pattern.
/// </summary>
public class TaskNestDbContext : DbContext
{
    private readonly ITenantProvider _tenantProvider;

    /// <summary>
    /// HardRemove pattern: repository bu set'e entity ID'sini ekler, SaveChanges gerçek silme yapar.
    /// Diğer tüm silmeler soft-delete olarak işlenir.
    /// </summary>
    public HashSet<Guid> HardDeleteIds { get; } = new HashSet<Guid>();

    public TaskNestDbContext(DbContextOptions<TaskNestDbContext> options, ITenantProvider tenantProvider)
        : base(options)
    {
        _tenantProvider = tenantProvider;
    }

    // DbSets
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<ListEntity> Lists => Set<ListEntity>();
    public DbSet<TaskItem> TaskItems => Set<TaskItem>();
    public DbSet<Subtask> Subtasks => Set<Subtask>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<TaskLabel> TaskLabels => Set<TaskLabel>();
    public DbSet<TaskAssignee> TaskAssignees => Set<TaskAssignee>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<InvitationToken> InvitationTokens => Set<InvitationToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        ApplyGlobalQueryFilters(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }

    /// <summary>
    /// Tenant-scoped entity'ler için combined filter (soft-delete + tenant izolasyonu).
    /// Non-tenant-scoped entity'ler için yalnızca soft-delete filter.
    /// Her entity için HasQueryFilter tek kez çağrılır — EF Core kısıtına uyum.
    /// </summary>
    private void ApplyGlobalQueryFilters(ModelBuilder modelBuilder)
    {
        // Tenant-scoped entities — combined filter
        modelBuilder.Entity<User>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<Workspace>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<WorkspaceMember>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<Project>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<ProjectMember>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<Board>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<ListEntity>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<TaskItem>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<Subtask>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<Comment>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<Attachment>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<TimeEntry>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<Label>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<TaskLabel>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        // TaskAssignee — soft-delete only (TenantId yok, TaskItem üzerinden izole edilir)
        modelBuilder.Entity<TaskAssignee>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<TaskAssignee>()
            .HasIndex(ta => new { ta.TaskItemId, ta.UserId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        modelBuilder.Entity<Notification>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<ActivityLog>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        modelBuilder.Entity<RefreshToken>().HasQueryFilter(e =>
            !e.IsDeleted && (_tenantProvider.TenantId == null || e.TenantId == _tenantProvider.TenantId));

        // Non-tenant-scoped entities — yalnızca soft-delete filter
        modelBuilder.Entity<Tenant>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<InvitationToken>().HasQueryFilter(e => !e.IsDeleted);
    }

    /// <summary>
    /// Audit alanlarını doldurur, soft-delete'i devreye sokar ve HardDeleteIds kontrolü yapar.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var entries = ChangeTracker.Entries<BaseEntity>().ToList();

        foreach (var entry in entries)
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    // TenantId boşsa provider'dan doldur
                    if (entry.Entity is ITenantScoped tenantScoped && tenantScoped.TenantId == Guid.Empty)
                    {
                        tenantScoped.TenantId = _tenantProvider.TenantId ?? Guid.Empty;
                    }
                    break;

                case EntityState.Modified:
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    break;

                case EntityState.Deleted:
                    if (HardDeleteIds.Contains(entry.Entity.Id))
                    {
                        // Gerçek silme — state Deleted olarak kalır
                        HardDeleteIds.Remove(entry.Entity.Id);
                    }
                    else
                    {
                        // Soft-delete: entity Modified'a çevrilir
                        entry.State = EntityState.Modified;
                        entry.Entity.IsDeleted = true;
                        entry.Entity.DeletedAt = DateTime.UtcNow;
                        entry.Entity.UpdatedAt = DateTime.UtcNow;
                    }
                    break;
            }
        }

        return await base.SaveChangesAsync(ct);
    }
}
