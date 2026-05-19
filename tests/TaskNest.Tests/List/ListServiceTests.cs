using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Activity;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Authorization;
using TaskNest.Core.Enums;
using TaskNest.Application.DTOs.List;
using TaskNest.Application.Lists;
using TaskNest.Application.Mappings;
using TaskNest.Application.RealTime;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
using BoardEntity = TaskNest.Core.Entities.Board;
using ListEntity = TaskNest.Core.Entities.List;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Tests.List;

public class ListServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly Mock<IBoardEventBroadcaster> _broadcaster;
    private readonly Mock<IActivityLogger> _activityLogger;
    private readonly IMapper _mapper;
    private readonly ListService _sut;

    private readonly Mock<IBoardRepository> _boardRepo;
    private readonly Mock<IListRepository> _listRepo;
    private readonly Mock<IGenericRepository<ListEntity>> _listGenericRepo;
    private readonly Mock<IGenericRepository<TaskItemEntity>> _taskRepo;

    public ListServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _auth = new Mock<IWorkspaceAuthorizationService>();
        _broadcaster = new Mock<IBoardEventBroadcaster>();
        _activityLogger = new Mock<IActivityLogger>();
        _activityLogger.Setup(a => a.LogAsync(It.IsAny<Guid>(), It.IsAny<ActivityAction>(),
            It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);
        // Tüm broadcast çağrıları no-op
        _broadcaster.Setup(b => b.BroadcastListCreatedAsync(It.IsAny<Guid>(), It.IsAny<Application.DTOs.List.ListDto>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);
        _broadcaster.Setup(b => b.BroadcastListUpdatedAsync(It.IsAny<Guid>(), It.IsAny<Application.DTOs.List.ListDto>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);
        _broadcaster.Setup(b => b.BroadcastListDeletedAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);
        _broadcaster.Setup(b => b.BroadcastListsReorderedAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);

        _boardRepo = new Mock<IBoardRepository>();
        _listRepo = new Mock<IListRepository>();
        _listGenericRepo = new Mock<IGenericRepository<ListEntity>>();
        _taskRepo = new Mock<IGenericRepository<TaskItemEntity>>();

        _uow.Setup(u => u.Boards).Returns(_boardRepo.Object);
        _uow.Setup(u => u.Lists).Returns(_listRepo.Object);
        _uow.Setup(u => u.Repository<ListEntity>()).Returns(_listGenericRepo.Object);
        _uow.Setup(u => u.Repository<TaskItemEntity>()).Returns(_taskRepo.Object);

        _listGenericRepo.Setup(r => r.AddAsync(It.IsAny<ListEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListEntity e, CancellationToken _) => e);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<BoardMappingProfile>();
            cfg.AddProfile<ListMappingProfile>();
            cfg.AddProfile<LabelMappingProfile>();
            cfg.AddProfile<TaskCardMappingProfile>();
        });
        _mapper = config.CreateMapper();
        _sut = new ListService(_uow.Object, _auth.Object, _mapper, _broadcaster.Object,
            _activityLogger.Object);
    }

    private BoardEntity MakeBoard(Guid? projectId = null) => new()
    {
        Id = Guid.NewGuid(),
        ProjectId = projectId ?? Guid.NewGuid(),
        Name = "Board",
        Position = 100m,
        CreatedByUserId = Guid.NewGuid(),
    };

    // ─── 1: Create — bottom insert ────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_BottomInsert_PositionIsMaxPlus100()
    {
        var board = MakeBoard();
        _boardRepo.Setup(r => r.GetByIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _listRepo.Setup(r => r.GetMaxPositionByBoardAsync(board.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(300m);

        var result = await _sut.CreateAsync(Guid.NewGuid(),
            new CreateListDto(board.Id, "Backlog", "#94A3B8"));

        result.Position.Should().Be(400m);
    }

    // ─── 2: Create — empty board ──────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_EmptyBoard_Position100()
    {
        var board = MakeBoard();
        _boardRepo.Setup(r => r.GetByIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _listRepo.Setup(r => r.GetMaxPositionByBoardAsync(board.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((decimal?)null);

        var result = await _sut.CreateAsync(Guid.NewGuid(),
            new CreateListDto(board.Id, "To Do", "#94A3B8"));

        result.Position.Should().Be(100m);
    }

    // ─── 3: Delete — has open tasks without force ──────────────────────────

    [Fact]
    public async Task DeleteAsync_HasOpenTasks_ThrowsBusinessRuleException()
    {
        var board = MakeBoard();
        var list = new ListEntity { Id = Guid.NewGuid(), BoardId = board.Id, Name = "T", Position = 100m };
        _listRepo.Setup(r => r.GetByIdAsync(list.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list);
        _boardRepo.Setup(r => r.GetByIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanManageProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepo.Setup(r => r.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<TaskItemEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = async () => await _sut.DeleteAsync(Guid.NewGuid(), list.Id, force: false);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "LIST_HAS_OPEN_TASKS");
    }

    // ─── 4: Delete — force=true removes tasks ─────────────────────────────

    [Fact]
    public async Task DeleteAsync_ForceTrue_CascadesAndDeletes()
    {
        var board = MakeBoard();
        var list = new ListEntity { Id = Guid.NewGuid(), BoardId = board.Id, Name = "T", Position = 100m };
        _listRepo.Setup(r => r.GetByIdAsync(list.Id, It.IsAny<CancellationToken>())).ReturnsAsync(list);
        _boardRepo.Setup(r => r.GetByIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanManageProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _taskRepo.Setup(r => r.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<TaskItemEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _taskRepo.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<TaskItemEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<TaskItemEntity>());

        await _sut.DeleteAsync(Guid.NewGuid(), list.Id, force: true);

        _listGenericRepo.Verify(r => r.Remove(It.IsAny<ListEntity>()), Times.Once);
    }

    // ─── 5: UpdatePosition — to top ───────────────────────────────────────

    [Fact]
    public async Task UpdatePositionAsync_ToTop_PositionIsHalfOfFirst()
    {
        var board = MakeBoard();
        var listToMove = new ListEntity { Id = Guid.NewGuid(), BoardId = board.Id, Position = 200m };
        var firstList = new ListEntity { Id = Guid.NewGuid(), BoardId = board.Id, Position = 100m };

        _listRepo.Setup(r => r.GetByIdAsync(listToMove.Id, It.IsAny<CancellationToken>())).ReturnsAsync(listToMove);
        _boardRepo.Setup(r => r.GetByIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _listRepo.Setup(r => r.GetByBoardOrderedAsync(board.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ListEntity> { firstList, listToMove });

        var result = await _sut.UpdatePositionAsync(Guid.NewGuid(), listToMove.Id,
            new ListPositionDto(null)); // null → başa taşı

        result.Position.Should().Be(50m); // 100 / 2
    }

    // ─── 6: UpdatePosition — between two lists ────────────────────────────

    [Fact]
    public async Task UpdatePositionAsync_Between_ReturnsAverage()
    {
        var board = MakeBoard();
        var listToMove = new ListEntity { Id = Guid.NewGuid(), BoardId = board.Id, Position = 400m };
        var l1 = new ListEntity { Id = Guid.NewGuid(), BoardId = board.Id, Position = 100m };
        var l2 = new ListEntity { Id = Guid.NewGuid(), BoardId = board.Id, Position = 300m };

        _listRepo.Setup(r => r.GetByIdAsync(listToMove.Id, It.IsAny<CancellationToken>())).ReturnsAsync(listToMove);
        _boardRepo.Setup(r => r.GetByIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _listRepo.Setup(r => r.GetByBoardOrderedAsync(board.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ListEntity> { l1, l2, listToMove });

        var result = await _sut.UpdatePositionAsync(Guid.NewGuid(), listToMove.Id,
            new ListPositionDto(l1.Id)); // l1'den sonra → l1(100) ve l2(300) arası

        result.Position.Should().Be(200m); // (100 + 300) / 2
    }

    // ─── 7: Reorder — renumbers 100/200/300 ───────────────────────────────

    [Fact]
    public async Task ReorderAsync_AllListsRenumbered()
    {
        var board = MakeBoard();
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var lists = ids.Select((id, i) => new ListEntity
        {
            Id = id,
            BoardId = board.Id,
            Position = (i + 1) * 50m // Eski düzensiz pozisyonlar
        }).ToList();

        _boardRepo.Setup(r => r.GetByIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _listRepo.Setup(r => r.GetByBoardOrderedAsync(board.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lists);

        await _sut.ReorderAsync(Guid.NewGuid(), new ReorderListsDto(board.Id, ids));

        lists[0].Position.Should().Be(100m);
        lists[1].Position.Should().Be(200m);
        lists[2].Position.Should().Be(300m);
    }

    // ─── 8: Create — board not found ──────────────────────────────────────

    [Fact]
    public async Task CreateAsync_BoardNotFound_ThrowsEntityNotFoundException()
    {
        _boardRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((BoardEntity?)null);

        var act = async () => await _sut.CreateAsync(Guid.NewGuid(),
            new CreateListDto(Guid.NewGuid(), "X"));

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }
}
