using Microsoft.EntityFrameworkCore.Storage;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Infrastructure.Repositories;

/// <summary>
/// Tüm repository'leri kapsar, transaction yönetimini sağlar.
/// Scoped lifetime: aynı HTTP isteğinde DbContext ile aynı instance paylaşılır.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly TaskNestDbContext _context;
    private IDbContextTransaction? _transaction;

    private IUserRepository? _users;
    private IWorkspaceRepository? _workspaces;
    private ITaskRepository? _tasks;
    private IBoardRepository? _boards;
    private IListRepository? _lists;
    private IProjectRepository? _projects;
    private ILabelRepository? _labels;
    private ISubtaskRepository? _subtasks;
    private ICommentRepository? _comments;
    private IAttachmentRepository? _attachments;
    private ITimeEntryRepository? _timeEntries;
    private ITenantRepository? _tenants;
    private INotificationRepository? _notifications;
    private IInvitationRepository? _invitations;
    private IActivityLogRepository? _activityLogs;

    public UnitOfWork(TaskNestDbContext context)
    {
        _context = context;
    }

    public IUserRepository Users => _users ??= new UserRepository(_context);
    public IWorkspaceRepository Workspaces => _workspaces ??= new WorkspaceRepository(_context);
    public ITaskRepository Tasks => _tasks ??= new TaskRepository(_context);
    public IBoardRepository Boards => _boards ??= new BoardRepository(_context);
    public IListRepository Lists => _lists ??= new ListRepository(_context);
    public IProjectRepository Projects => _projects ??= new ProjectRepository(_context);
    public ILabelRepository Labels => _labels ??= new LabelRepository(_context);
    public ISubtaskRepository Subtasks => _subtasks ??= new SubtaskRepository(_context);
    public ICommentRepository Comments => _comments ??= new CommentRepository(_context);
    public IAttachmentRepository Attachments => _attachments ??= new AttachmentRepository(_context);
    public ITimeEntryRepository TimeEntries => _timeEntries ??= new TimeEntryRepository(_context);
    public ITenantRepository Tenants => _tenants ??= new TenantRepository(_context);
    public INotificationRepository Notifications => _notifications ??= new NotificationRepository(_context);
    public IInvitationRepository Invitations => _invitations ??= new InvitationRepository(_context);
    public IActivityLogRepository ActivityLogs => _activityLogs ??= new ActivityLogRepository(_context);

    public IGenericRepository<T> Repository<T>() where T : BaseEntity
        => new GenericRepository<T>(_context);

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
        => await _context.SaveChangesAsync(ct);

    public async Task BeginTransactionAsync(CancellationToken ct = default)
        => _transaction = await _context.Database.BeginTransactionAsync(ct);

    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (_transaction is not null)
        {
            await _transaction.CommitAsync(ct);
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackAsync(CancellationToken ct = default)
    {
        if (_transaction is not null)
        {
            await _transaction.RollbackAsync(ct);
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
    }
}
