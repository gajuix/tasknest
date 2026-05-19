using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Activity;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Authorization;
using TaskNest.Core.Enums;
using TaskNest.Application.Boards;
using TaskNest.Application.DTOs.Board;
using TaskNest.Application.Mappings;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
using BoardEntity = TaskNest.Core.Entities.Board;
using ListEntity = TaskNest.Core.Entities.List;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Tests.Board;

public class BoardServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly Mock<IActivityLogger> _activityLogger;
    private readonly IMapper _mapper;
    private readonly BoardService _sut;

    private readonly Mock<IBoardRepository> _boardRepo;
    private readonly Mock<IGenericRepository<BoardEntity>> _boardGenericRepo;
    private readonly Mock<IGenericRepository<ListEntity>> _listRepo;
    private readonly Mock<IGenericRepository<TaskItemEntity>> _taskRepo;

    public BoardServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _auth = new Mock<IWorkspaceAuthorizationService>();
        _activityLogger = new Mock<IActivityLogger>();
        _activityLogger.Setup(a => a.LogAsync(It.IsAny<Guid>(), It.IsAny<ActivityAction>(),
            It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        _boardRepo = new Mock<IBoardRepository>();
        _boardGenericRepo = new Mock<IGenericRepository<BoardEntity>>();
        _listRepo = new Mock<IGenericRepository<ListEntity>>();
        _taskRepo = new Mock<IGenericRepository<TaskItemEntity>>();

        _uow.Setup(u => u.Boards).Returns(_boardRepo.Object);
        _uow.Setup(u => u.Repository<BoardEntity>()).Returns(_boardGenericRepo.Object);
        _uow.Setup(u => u.Repository<ListEntity>()).Returns(_listRepo.Object);
        _uow.Setup(u => u.Repository<TaskItemEntity>()).Returns(_taskRepo.Object);

        _boardGenericRepo.Setup(r => r.AddAsync(It.IsAny<BoardEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((BoardEntity e, CancellationToken _) => e);
        _listRepo.Setup(r => r.AddAsync(It.IsAny<ListEntity>(), It.IsAny<CancellationToken>()))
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
        _sut = new BoardService(_uow.Object, _auth.Object, _mapper, _activityLogger.Object);
    }

    // ─── 1: Create happy path ──────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_ValidData_ReturnsBoardDto()
    {
        var projectId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _boardRepo.Setup(r => r.GetMaxPositionByProjectAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((decimal?)null);

        var result = await _sut.CreateAsync(Guid.NewGuid(), new CreateBoardDto(projectId, "Sprint 1"));

        result.Name.Should().Be("Sprint 1");
        result.Position.Should().Be(100m); // İlk board → 100
    }

    // ─── 2: Create position calculation ───────────────────────────────────

    [Fact]
    public async Task CreateAsync_ExistingBoards_PositionIsMaxPlus100()
    {
        var projectId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _boardRepo.Setup(r => r.GetMaxPositionByProjectAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(300m);

        var result = await _sut.CreateAsync(Guid.NewGuid(), new CreateBoardDto(projectId, "Sprint 2"));

        result.Position.Should().Be(400m);
    }

    // ─── 3: Create adds 3 default lists ───────────────────────────────────

    [Fact]
    public async Task CreateAsync_AddsThreeDefaultLists()
    {
        var projectId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _boardRepo.Setup(r => r.GetMaxPositionByProjectAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((decimal?)null);

        await _sut.CreateAsync(Guid.NewGuid(), new CreateBoardDto(projectId, "B"));

        _listRepo.Verify(r => r.AddAsync(It.IsAny<ListEntity>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    // ─── 4: GetFull — access check ────────────────────────────────────────

    [Fact]
    public async Task GetFullAsync_EnsureAccessCalled()
    {
        var board = TestDataBuilder.BuildBoard(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        board.Lists = new List<ListEntity>();
        _boardRepo.Setup(r => r.GetWithListsAndTasksAsync(board.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _sut.GetFullAsync(Guid.NewGuid(), board.Id);

        _auth.Verify(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── 5: GetFull — not found ────────────────────────────────────────────

    [Fact]
    public async Task GetFullAsync_NotFound_ThrowsEntityNotFoundException()
    {
        _boardRepo.Setup(r => r.GetWithListsAndTasksAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((BoardEntity?)null);

        var act = async () => await _sut.GetFullAsync(Guid.NewGuid(), Guid.NewGuid());

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    // ─── 6: Delete — cascade ──────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_CascadesSoftDelete()
    {
        var board = TestDataBuilder.BuildBoard(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        _boardRepo.Setup(r => r.GetByIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.EnsureCanManageProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _listRepo.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<ListEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ListEntity>());

        await _sut.DeleteAsync(Guid.NewGuid(), board.Id);

        _boardGenericRepo.Verify(r => r.Remove(It.IsAny<BoardEntity>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── 7: Update position — to top ──────────────────────────────────────

    [Fact]
    public async Task UpdatePositionAsync_ToTop_PositionIsHalfOfFirst()
    {
        var projectId = Guid.NewGuid();
        var boardId = Guid.NewGuid();
        var board = new BoardEntity { Id = boardId, ProjectId = projectId, Position = 200m };
        var otherBoard = new BoardEntity { Id = Guid.NewGuid(), ProjectId = projectId, Position = 100m };

        _boardRepo.Setup(r => r.GetByIdAsync(boardId, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _boardRepo.Setup(r => r.GetByProjectOrderedAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<BoardEntity> { otherBoard, board });
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _sut.UpdatePositionAsync(Guid.NewGuid(), boardId,
            new BoardPositionDto(null)); // afterBoardId = null → başa taşı

        result.Position.Should().Be(50m); // 100 / 2
    }

    // ─── 8: GetByProject returns ordered list ─────────────────────────────

    [Fact]
    public async Task GetByProjectAsync_ReturnsOrderedBoards()
    {
        var projectId = Guid.NewGuid();
        var boards = new List<BoardEntity>
        {
            new() { Id = Guid.NewGuid(), ProjectId = projectId, Position = 100m, Name = "A" },
            new() { Id = Guid.NewGuid(), ProjectId = projectId, Position = 200m, Name = "B" },
        };
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _boardRepo.Setup(r => r.GetByProjectOrderedAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(boards);

        var result = await _sut.GetByProjectAsync(Guid.NewGuid(), projectId);

        result.Should().HaveCount(2);
        result[0].Position.Should().BeLessThan(result[1].Position);
    }
}
