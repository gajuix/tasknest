using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

/// <summary>
/// Bağımlı repository'leri bir araya toplar ve transaction yönetimi sağlar.
/// Servisler bu interface aracılığıyla tüm repository'lere erişir.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IUserRepository Users { get; }
    IWorkspaceRepository Workspaces { get; }
    ITaskRepository Tasks { get; }
    IBoardRepository Boards { get; }
    IListRepository Lists { get; }
    IProjectRepository Projects { get; }
    ILabelRepository Labels { get; }
    ISubtaskRepository Subtasks { get; }
    ICommentRepository Comments { get; }
    IAttachmentRepository Attachments { get; }
    ITimeEntryRepository TimeEntries { get; }
    ITenantRepository Tenants { get; }
    INotificationRepository Notifications { get; }
    IInvitationRepository Invitations { get; }
    IActivityLogRepository ActivityLogs { get; }

    /// <summary>Belirli entity türü için generic repository döner.</summary>
    IGenericRepository<T> Repository<T>() where T : BaseEntity;

    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
}
