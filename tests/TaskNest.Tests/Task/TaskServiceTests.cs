using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Activity;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Authorization;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.Mappings;
using TaskNest.Application.RealTime;
using TaskNest.Application.Tasks;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
using BoardEntity = TaskNest.Core.Entities.Board;
using LabelEntity = TaskNest.Core.Entities.Label;
using ListEntity = TaskNest.Core.Entities.List;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;
using TaskLabelEntity = TaskNest.Core.Entities.TaskLabel;
using UserEntity = TaskNest.Core.Entities.User;

namespace TaskNest.Tests.Tasks;

public class TaskServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly Mock<IBoardEventBroadcaster> _broadcaster;
    private readonly Mock<IActivityLogger> _activityLogger;
    private readonly IMapper _mapper;
    private readonly TaskService _sut;

    private readonly Mock<ITaskRepository> _taskRepo;
    private readonly Mock<IListRepository> _listRepo;
    private readonly Mock<IBoardRepository> _boardRepo;
    private readonly Mock<ILabelRepository> _labelRepo;
    private readonly Mock<IGenericRepository<TaskItemEntity>> _taskGenericRepo;
    private readonly Mock<IGenericRepository<TaskLabelEntity>> _taskLabelRepo;
    private readonly Mock<IGenericRepository<UserEntity>> _userGenericRepoForTask;

    public TaskServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _auth = new Mock<IWorkspaceAuthorizationService>();
        _broadcaster = new Mock<IBoardEventBroadcaster>();
        _activityLogger = new Mock<IActivityLogger>();
        _activityLogger.Setup(a => a.LogAsync(It.IsAny<Guid>(), It.IsAny<ActivityAction>(),
            It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);
        // Broadcaster best-effort — tüm çağrılar Task.CompletedTask döner
        _broadcaster.Setup(b => b.BroadcastTaskCreatedAsync(It.IsAny<Guid>(), It.IsAny<TaskNest.Application.DTOs.Task.TaskDto>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);
        _broadcaster.Setup(b => b.BroadcastTaskUpdatedAsync(It.IsAny<Guid>(), It.IsAny<TaskNest.Application.DTOs.Task.TaskDto>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);
        _broadcaster.Setup(b => b.BroadcastTaskMovedAsync(It.IsAny<Guid>(), It.IsAny<TaskNest.Application.RealTime.Events.TaskMovedEvent>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);
        _broadcaster.Setup(b => b.BroadcastTaskDeletedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);

        _taskRepo = new Mock<ITaskRepository>();
        _listRepo = new Mock<IListRepository>();
        _boardRepo = new Mock<IBoardRepository>();
        _labelRepo = new Mock<ILabelRepository>();
        _taskGenericRepo = new Mock<IGenericRepository<TaskItemEntity>>();
        _taskLabelRepo = new Mock<IGenericRepository<TaskLabelEntity>>();

        _userGenericRepoForTask = new Mock<IGenericRepository<UserEntity>>();
        _userGenericRepoForTask.Setup(r => r.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        _uow.Setup(u => u.Tasks).Returns(_taskRepo.Object);
        _uow.Setup(u => u.Lists).Returns(_listRepo.Object);
        _uow.Setup(u => u.Boards).Returns(_boardRepo.Object);
        _uow.Setup(u => u.Labels).Returns(_labelRepo.Object);
        _uow.Setup(u => u.Repository<TaskItemEntity>()).Returns(_taskGenericRepo.Object);
        _uow.Setup(u => u.Repository<TaskLabelEntity>()).Returns(_taskLabelRepo.Object);
        _uow.Setup(u => u.Repository<UserEntity>()).Returns(_userGenericRepoForTask.Object);

        _taskGenericRepo.Setup(r => r.AddAsync(It.IsAny<TaskItemEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskItemEntity e, CancellationToken _) => e);
        _taskLabelRepo.Setup(r => r.AddAsync(It.IsAny<TaskLabelEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskLabelEntity e, CancellationToken _) => e);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<TaskMappingProfile>();
            cfg.AddProfile<LabelMappingProfile>();
        });
        _mapper = config.CreateMapper();
        _sut = new TaskService(_uow.Object, _auth.Object, _mapper, _broadcaster.Object,
            _activityLogger.Object);
    }

    private (ListEntity List, BoardEntity Board) MakeListBoard(Guid projectId)
    {
        var (tenant, owner) = TestDataBuilder.BuildTenantWithOwner();
        var board = TestDataBuilder.BuildBoard(tenant.Id, projectId, owner.Id);
        var list = TestDataBuilder.BuildList(tenant.Id, board.Id);
        board.ProjectId = projectId;
        return (list, board);
    }

    private TaskItemEntity MakeTask(Guid listId, Guid projectId)
    {
        return new TaskItemEntity
        {
            Id = Guid.NewGuid(),
            ListId = listId,
            ProjectId = projectId,
            Title = "Test Task",
            Position = 100m,
            Priority = TaskPriority.Normal,
            CreatedByUserId = Guid.NewGuid(),
            Subtasks = new List<Subtask>(),
            TaskLabels = new List<TaskLabelEntity>(),
            TimeEntries = new List<TimeEntry>(),
            Comments = new List<Comment>(),
            Attachments = new List<Attachment>(),
            ExternalUuid = Guid.NewGuid().ToString(),
        };
    }

    // â”€â”€â”€ 1: Create happy path â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CreateAsync_ValidData_ReturnsTaskDto()
    {
        var projectId = Guid.NewGuid();
        var (list, board) = MakeListBoard(projectId);

        _listRepo.Setup(r => r.GetByIdAsync(list.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list);
        _boardRepo.Setup(r => r.GetByIdAsync(list.BoardId, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepo.Setup(r => r.GetMaxPositionInListAsync(list.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((decimal?)null);

        var task = MakeTask(list.Id, projectId);
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        var dto = new CreateTaskDto(list.Id, "New Task", Priority: "Normal");

        var result = await _sut.CreateAsync(Guid.NewGuid(), dto);

        result.Title.Should().Be("Test Task");
        result.Position.Should().Be(100m); // BoÅŸ liste â†’ 100
    }

    // â”€â”€â”€ 2: Create â€” invalid list â†’ 404 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CreateAsync_InvalidList_ThrowsEntityNotFoundException()
    {
        _listRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListEntity?)null);

        var act = async () => await _sut.CreateAsync(Guid.NewGuid(),
            new CreateTaskDto(Guid.NewGuid(), "T"));

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    // â”€â”€â”€ 3: Move â€” within same list â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task MoveAsync_WithinSameList_RecalculatesPosition()
    {
        var projectId = Guid.NewGuid();
        var (list, board) = MakeListBoard(projectId);
        var task = MakeTask(list.Id, projectId);

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _listRepo.Setup(r => r.GetByIdAsync(list.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepo.Setup(r => r.GetMaxPositionInListAsync(list.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(300m);

        var savedTask = MakeTask(list.Id, projectId);
        savedTask.Position = 400m;
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedTask);

        var dto = new MoveTaskDto(list.Id); // AynÄ± liste, sona taÅŸÄ±

        var result = await _sut.MoveAsync(Guid.NewGuid(), task.Id, dto);

        _taskGenericRepo.Verify(r => r.Update(It.IsAny<TaskItemEntity>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // â”€â”€â”€ 4: Move â€” between lists, same board â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task MoveAsync_BetweenLists_SameBoard_Succeeds()
    {
        var projectId = Guid.NewGuid();
        var (_, board) = MakeListBoard(projectId);
        var list1 = TestDataBuilder.BuildList(board.TenantId, board.Id, 100m);
        var list2 = TestDataBuilder.BuildList(board.TenantId, board.Id, 200m);
        var task = MakeTask(list1.Id, projectId);

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _listRepo.Setup(r => r.GetByIdAsync(list1.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list1);
        _listRepo.Setup(r => r.GetByIdAsync(list2.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list2);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepo.Setup(r => r.GetMaxPositionInListAsync(list2.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((decimal?)null);
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        var dto = new MoveTaskDto(list2.Id); // FarklÄ± listeye, sona

        await _sut.MoveAsync(Guid.NewGuid(), task.Id, dto);

        // task.ListId gÃ¼ncellendi mi?
        _taskGenericRepo.Verify(r => r.Update(It.Is<TaskItemEntity>(t => t.ListId == list2.Id)), Times.Once);
    }

    // â”€â”€â”€ 5: Move â€” different board â†’ BusinessRuleException â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task MoveAsync_DifferentBoard_ThrowsBusinessRuleException()
    {
        var projectId = Guid.NewGuid();
        var boardId1 = Guid.NewGuid();
        var boardId2 = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var list1 = new ListEntity { Id = Guid.NewGuid(), BoardId = boardId1, TenantId = tenantId, Name = "L1", Position = 100m };
        var list2 = new ListEntity { Id = Guid.NewGuid(), BoardId = boardId2, TenantId = tenantId, Name = "L2", Position = 100m };
        var task = MakeTask(list1.Id, projectId);

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _listRepo.Setup(r => r.GetByIdAsync(list1.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list1);
        _listRepo.Setup(r => r.GetByIdAsync(list2.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list2);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var act = async () => await _sut.MoveAsync(Guid.NewGuid(), task.Id, new MoveTaskDto(list2.Id));

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "INVALID_MOVE");
    }

    // â”€â”€â”€ 6: Move â€” empty target list â†’ position 100 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task MoveAsync_EmptyTargetList_PositionIs100()
    {
        var projectId = Guid.NewGuid();
        var (_, board) = MakeListBoard(projectId);
        var list1 = TestDataBuilder.BuildList(board.TenantId, board.Id, 100m);
        var list2 = TestDataBuilder.BuildList(board.TenantId, board.Id, 200m);
        var task = MakeTask(list1.Id, projectId);

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _listRepo.Setup(r => r.GetByIdAsync(list1.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list1);
        _listRepo.Setup(r => r.GetByIdAsync(list2.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list2);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepo.Setup(r => r.GetMaxPositionInListAsync(list2.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((decimal?)null); // BoÅŸ liste
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        await _sut.MoveAsync(Guid.NewGuid(), task.Id, new MoveTaskDto(list2.Id));

        _taskGenericRepo.Verify(r => r.Update(It.Is<TaskItemEntity>(t => t.Position == 100m)), Times.Once);
    }

    // â”€â”€â”€ 7: Assign happy path â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task AssignAsync_ValidUser_UpdatesAssignee()
    {
        var projectId = Guid.NewGuid();
        var task = MakeTask(Guid.NewGuid(), projectId);
        var assigneeId = Guid.NewGuid();

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        await _sut.AssignAsync(Guid.NewGuid(), task.Id, new AssignTaskDto(assigneeId));

        _taskGenericRepo.Verify(r => r.Update(It.Is<TaskItemEntity>(t => t.AssigneeUserId == assigneeId)), Times.Once);
    }

    // â”€â”€â”€ 8: Assign null â†’ unassign â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task AssignAsync_NullUser_Unassigns()
    {
        var projectId = Guid.NewGuid();
        var task = MakeTask(Guid.NewGuid(), projectId);
        task.AssigneeUserId = Guid.NewGuid();

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        await _sut.AssignAsync(Guid.NewGuid(), task.Id, new AssignTaskDto(null));

        _taskGenericRepo.Verify(r => r.Update(It.Is<TaskItemEntity>(t => t.AssigneeUserId == null)), Times.Once);
    }

    // â”€â”€â”€ 9: Complete true â†’ sets CompletedAt â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CompleteAsync_True_SetsCompletedAt()
    {
        var task = MakeTask(Guid.NewGuid(), Guid.NewGuid());
        task.IsCompleted = false;

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        await _sut.CompleteAsync(Guid.NewGuid(), task.Id, new CompleteTaskDto(true));

        _taskGenericRepo.Verify(r => r.Update(It.Is<TaskItemEntity>(t => t.IsCompleted && t.CompletedAt.HasValue)), Times.Once);
    }

    // â”€â”€â”€ 10: Complete false â†’ clears CompletedAt â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CompleteAsync_False_ClearsCompletedAt()
    {
        var task = MakeTask(Guid.NewGuid(), Guid.NewGuid());
        task.IsCompleted = true;
        task.CompletedAt = DateTime.UtcNow;

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        await _sut.CompleteAsync(Guid.NewGuid(), task.Id, new CompleteTaskDto(false));

        _taskGenericRepo.Verify(r => r.Update(It.Is<TaskItemEntity>(t => !t.IsCompleted && !t.CompletedAt.HasValue)), Times.Once);
    }

    // â”€â”€â”€ 11: UpdateLabels â€” replaces all â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task UpdateLabelsAsync_ReplacesAllLabels()
    {
        var projectId = Guid.NewGuid();
        var task = MakeTask(Guid.NewGuid(), projectId);
        var labelId = Guid.NewGuid();
        var label = new LabelEntity { Id = labelId, ProjectId = projectId, Name = "Bug", Color = "#EF4444" };

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _labelRepo.Setup(r => r.GetByIdAsync(labelId, It.IsAny<CancellationToken>())).ReturnsAsync(label);
        _taskLabelRepo.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<TaskLabelEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TaskLabelEntity>());
        _taskRepo.Setup(r => r.GetByIdWithDetailsAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        await _sut.UpdateLabelsAsync(Guid.NewGuid(), task.Id, new UpdateTaskLabelsDto(new[] { labelId }));

        _taskLabelRepo.Verify(r => r.AddAsync(It.IsAny<TaskLabelEntity>(), It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // â”€â”€â”€ 12: UpdateLabels â€” wrong project label â†’ BusinessRuleException â”€â”€â”€

    [Fact]
    public async Task UpdateLabelsAsync_WrongProjectLabel_ThrowsBusinessRuleException()
    {
        var projectId = Guid.NewGuid();
        var task = MakeTask(Guid.NewGuid(), projectId);
        var labelId = Guid.NewGuid();
        var wrongLabel = new LabelEntity
        {
            Id = labelId,
            ProjectId = Guid.NewGuid(), // FarklÄ± proje!
            Name = "Bug",
            Color = "#EF4444"
        };

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _labelRepo.Setup(r => r.GetByIdAsync(labelId, It.IsAny<CancellationToken>())).ReturnsAsync(wrongLabel);

        var act = async () => await _sut.UpdateLabelsAsync(Guid.NewGuid(), task.Id,
            new UpdateTaskLabelsDto(new[] { labelId }));

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "INVALID_LABEL");
    }
}
