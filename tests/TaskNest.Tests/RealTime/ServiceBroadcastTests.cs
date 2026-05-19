using FluentAssertions;
using Moq;
using TaskNest.Application.Activity;
using TaskNest.Application.Authorization;
using TaskNest.Application.Comments;
using TaskNest.Application.DTOs.Comment;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.Lists;
using TaskNest.Application.Mappings;
using TaskNest.Application.RealTime;
using TaskNest.Application.RealTime.Events;
using TaskNest.Application.Tasks;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Interfaces;
using AutoMapper;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Tests.Helpers;
using ListEntity = TaskNest.Core.Entities.List;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;
using TaskLabelEntity = TaskNest.Core.Entities.TaskLabel;
using UserEntity = TaskNest.Core.Entities.User;

namespace TaskNest.Tests.RealTime;

/// <summary>Service metodlarının broadcaster'ı doğru çağırdığını doğrular.</summary>
public class ServiceBroadcastTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly Mock<IBoardEventBroadcaster> _broadcaster;
    private readonly Mock<IActivityLogger> _activityLogger;
    private readonly IMapper _mapper;

    private readonly Mock<ITaskRepository> _taskRepo;
    private readonly Mock<IListRepository> _listRepo;
    private readonly Mock<IBoardRepository> _boardRepo;
    private readonly Mock<ILabelRepository> _labelRepo;
    private readonly Mock<IGenericRepository<TaskItemEntity>> _taskGenericRepo;
    private readonly Mock<IGenericRepository<TaskLabelEntity>> _taskLabelRepo;
    private readonly Mock<IGenericRepository<UserEntity>> _userGenericRepo;

    public ServiceBroadcastTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _auth = new Mock<IWorkspaceAuthorizationService>();
        _broadcaster = new Mock<IBoardEventBroadcaster>();
        _activityLogger = new Mock<IActivityLogger>();
        _activityLogger.Setup(a => a.LogAsync(It.IsAny<Guid>(), It.IsAny<ActivityAction>(),
            It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        _taskRepo = new Mock<ITaskRepository>();
        _listRepo = new Mock<IListRepository>();
        _boardRepo = new Mock<IBoardRepository>();
        _labelRepo = new Mock<ILabelRepository>();
        _taskGenericRepo = new Mock<IGenericRepository<TaskItemEntity>>();
        _taskLabelRepo = new Mock<IGenericRepository<TaskLabelEntity>>();
        _userGenericRepo = new Mock<IGenericRepository<UserEntity>>();

        _uow.Setup(u => u.Tasks).Returns(_taskRepo.Object);
        _uow.Setup(u => u.Lists).Returns(_listRepo.Object);
        _uow.Setup(u => u.Boards).Returns(_boardRepo.Object);
        _uow.Setup(u => u.Labels).Returns(_labelRepo.Object);
        _uow.Setup(u => u.Repository<TaskItemEntity>()).Returns(_taskGenericRepo.Object);
        _uow.Setup(u => u.Repository<TaskLabelEntity>()).Returns(_taskLabelRepo.Object);
        _uow.Setup(u => u.Repository<UserEntity>()).Returns(_userGenericRepo.Object);

        _taskGenericRepo.Setup(r => r.AddAsync(It.IsAny<TaskItemEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskItemEntity e, CancellationToken _) => e);
        _taskLabelRepo.Setup(r => r.AddAsync(It.IsAny<TaskLabelEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskLabelEntity e, CancellationToken _) => e);

        // Broadcaster: tüm çağrılar Task.CompletedTask
        _broadcaster.Setup(b => b.BroadcastTaskCreatedAsync(It.IsAny<Guid>(), It.IsAny<TaskDto>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);
        _broadcaster.Setup(b => b.BroadcastTaskMovedAsync(It.IsAny<Guid>(), It.IsAny<TaskMovedEvent>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);
        _broadcaster.Setup(b => b.BroadcastListDeletedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);
        _broadcaster.Setup(b => b.BroadcastCommentAddedAsync(It.IsAny<Guid>(), It.IsAny<CommentDto>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<TaskMappingProfile>();
            cfg.AddProfile<LabelMappingProfile>();
            cfg.AddProfile<ListMappingProfile>();
            cfg.AddProfile<TaskCardMappingProfile>();
            cfg.AddProfile<BoardMappingProfile>();
            cfg.AddProfile<CommentMappingProfile>();
        });
        _mapper = config.CreateMapper();
    }

    private TaskItemEntity MakeTask(Guid listId, Guid projectId, Guid tenantId = default) => new()
    {
        Id = Guid.NewGuid(), ListId = listId, ProjectId = projectId,
        TenantId = tenantId == default ? Guid.NewGuid() : tenantId,
        Title = "T", Position = 100m, Priority = TaskPriority.Normal,
        CreatedByUserId = Guid.NewGuid(), Subtasks = new List<Subtask>(),
        TaskLabels = new List<TaskLabelEntity>(), TimeEntries = new List<TimeEntry>(),
        Comments = new List<Comment>(), Attachments = new List<Attachment>(),
        ExternalUuid = Guid.NewGuid().ToString(),
    };

    // ─── 1: TaskService.CreateAsync calls BroadcastTaskCreated ───────────

    [Fact]
    public async Task TaskService_CreateAsync_CallsBroadcaster()
    {
        var projectId = Guid.NewGuid();
        var (tenant, owner) = TestDataBuilder.BuildTenantWithOwner();
        var board = TestDataBuilder.BuildBoard(tenant.Id, projectId, owner.Id);
        var list = TestDataBuilder.BuildList(tenant.Id, board.Id);

        _listRepo.Setup(r => r.GetByIdAsync(list.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list);
        _boardRepo.Setup(r => r.GetByIdAsync(list.BoardId, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);
        _taskRepo.Setup(r => r.GetMaxPositionInListAsync(list.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((decimal?)null);

        var task = MakeTask(list.Id, projectId, tenant.Id);
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        var sut = new TaskService(_uow.Object, _auth.Object, _mapper, _broadcaster.Object,
            _activityLogger.Object);
        await sut.CreateAsync(Guid.NewGuid(), new CreateTaskDto(list.Id, "New Task"));

        _broadcaster.Verify(b => b.BroadcastTaskCreatedAsync(
            board.Id, It.IsAny<TaskDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── 2: TaskService.MoveAsync broadcasts TaskMovedEvent ───────────────

    [Fact]
    public async Task TaskService_MoveAsync_BroadcastsTaskMovedEvent()
    {
        var projectId = Guid.NewGuid();
        var (tenant, owner) = TestDataBuilder.BuildTenantWithOwner();
        var board = TestDataBuilder.BuildBoard(tenant.Id, projectId, owner.Id);
        var list1 = TestDataBuilder.BuildList(tenant.Id, board.Id, 100m);
        var list2 = TestDataBuilder.BuildList(tenant.Id, board.Id, 200m);
        var task = MakeTask(list1.Id, projectId, tenant.Id);

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _listRepo.Setup(r => r.GetByIdAsync(list1.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list1);
        _listRepo.Setup(r => r.GetByIdAsync(list2.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list2);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);
        _taskRepo.Setup(r => r.GetMaxPositionInListAsync(list2.Id, It.IsAny<CancellationToken>())).ReturnsAsync((decimal?)null);
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _userGenericRepo.Setup(r => r.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(), It.IsAny<CancellationToken>())).ReturnsAsync(owner);

        var sut = new TaskService(_uow.Object, _auth.Object, _mapper, _broadcaster.Object,
            _activityLogger.Object);
        await sut.MoveAsync(owner.Id, task.Id, new MoveTaskDto(list2.Id));

        _broadcaster.Verify(b => b.BroadcastTaskMovedAsync(
            board.Id, It.Is<TaskMovedEvent>(e => e.ToListId == list2.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── 3: ListService.DeleteAsync broadcasts ListDeleted ────────────────

    [Fact]
    public async Task ListService_DeleteAsync_BroadcastsListDeleted()
    {
        var projectId = Guid.NewGuid();
        var (tenant, owner) = TestDataBuilder.BuildTenantWithOwner();
        var board = TestDataBuilder.BuildBoard(tenant.Id, projectId, owner.Id);
        var list = TestDataBuilder.BuildList(tenant.Id, board.Id);

        _listRepo.Setup(r => r.GetByIdAsync(list.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list);
        _boardRepo.Setup(r => r.GetByIdAsync(list.BoardId, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanManageProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);
        _taskRepo.Setup(r => r.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<TaskItemEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var listGenericRepo = new Mock<IGenericRepository<ListEntity>>();
        _uow.Setup(u => u.Repository<ListEntity>()).Returns(listGenericRepo.Object);

        var sut = new ListService(_uow.Object, _auth.Object, _mapper, _broadcaster.Object,
            _activityLogger.Object);
        await sut.DeleteAsync(Guid.NewGuid(), list.Id, force: false);

        _broadcaster.Verify(b => b.BroadcastListDeletedAsync(
            board.Id, list.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── 4: CommentService.CreateAsync broadcasts CommentAdded ───────────

    [Fact]
    public async Task CommentService_CreateAsync_BroadcastsCommentAdded()
    {
        var (tenant, owner) = TestDataBuilder.BuildTenantWithOwner();
        var board = TestDataBuilder.BuildBoard(tenant.Id, Guid.NewGuid(), owner.Id);
        var list = TestDataBuilder.BuildList(tenant.Id, board.Id);
        var task = MakeTask(list.Id, board.ProjectId, tenant.Id);

        var taskGenericRepo = new Mock<IGenericRepository<TaskItemEntity>>();
        taskGenericRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var userRepo = new Mock<IUserRepository>();
        userRepo.Setup(r => r.GetByIdAsync(owner.Id, It.IsAny<CancellationToken>())).ReturnsAsync(owner);

        var projectRepo = new Mock<IProjectRepository>();
        projectRepo.Setup(r => r.GetMembersAsync(task.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ProjectMember>());

        var commentGenericRepo = new Mock<IGenericRepository<Comment>>();
        commentGenericRepo.Setup(r => r.AddAsync(It.IsAny<Comment>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Comment c, CancellationToken _) => c);

        var notifRepo = new Mock<IGenericRepository<Notification>>();
        notifRepo.Setup(r => r.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Notification n, CancellationToken _) => n);

        _uow.Setup(u => u.Repository<TaskItemEntity>()).Returns(taskGenericRepo.Object);
        _uow.Setup(u => u.Users).Returns(userRepo.Object);
        _uow.Setup(u => u.Projects).Returns(projectRepo.Object);
        _uow.Setup(u => u.Repository<Comment>()).Returns(commentGenericRepo.Object);
        _uow.Setup(u => u.Repository<Notification>()).Returns(notifRepo.Object);
        _listRepo.Setup(r => r.GetByIdAsync(list.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list);

        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        var mapperConfig = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<CommentMappingProfile>();
        });
        var commentMapper = mapperConfig.CreateMapper();

        var sut = new CommentService(_uow.Object, _auth.Object, commentMapper, _broadcaster.Object,
            _activityLogger.Object);
        await sut.CreateAsync(owner.Id, new CreateCommentDto(task.Id, "Test comment"));

        _broadcaster.Verify(b => b.BroadcastCommentAddedAsync(
            board.Id, It.IsAny<CommentDto>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
