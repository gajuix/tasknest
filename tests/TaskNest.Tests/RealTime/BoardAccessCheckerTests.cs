using FluentAssertions;
using Moq;
using TaskNest.Application.Authorization;
using TaskNest.Application.RealTime;
using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
using BoardEntity = TaskNest.Core.Entities.Board;
using UserEntity = TaskNest.Core.Entities.User;

namespace TaskNest.Tests.RealTime;

public class BoardAccessCheckerTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly BoardAccessChecker _sut;

    private readonly Mock<IBoardRepository> _boardRepo;
    private readonly Mock<IGenericRepository<UserEntity>> _userRepo;

    public BoardAccessCheckerTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _auth = new Mock<IWorkspaceAuthorizationService>();
        _boardRepo = new Mock<IBoardRepository>();
        _userRepo = new Mock<IGenericRepository<UserEntity>>();

        _uow.Setup(u => u.Boards).Returns(_boardRepo.Object);
        _uow.Setup(u => u.Repository<UserEntity>()).Returns(_userRepo.Object);

        _sut = new BoardAccessChecker(_uow.Object, _auth.Object);
    }

    // ─── 1: Tenant Owner her board'a erişir ───────────────────────────────

    [Fact]
    public async Task CanUserAccessBoardAsync_TenantOwner_ReturnsTrue()
    {
        var board = TestDataBuilder.BuildBoard(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        _boardRepo.Setup(r => r.GetByIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.CanAccessProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _sut.CanUserAccessBoardAsync(Guid.NewGuid(), board.Id);

        result.Should().BeTrue();
    }

    // ─── 2: Proje üyesi kendi board'una erişir ────────────────────────────

    [Fact]
    public async Task CanUserAccessBoardAsync_ProjectMember_ReturnsTrue()
    {
        var board = TestDataBuilder.BuildBoard(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        _boardRepo.Setup(r => r.GetByIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.CanAccessProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await _sut.CanUserAccessBoardAsync(Guid.NewGuid(), board.Id);

        result.Should().BeTrue();
    }

    // ─── 3: Üye olmayan kullanıcı erişemez ────────────────────────────────

    [Fact]
    public async Task CanUserAccessBoardAsync_NonMember_ReturnsFalse()
    {
        var board = TestDataBuilder.BuildBoard(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        _boardRepo.Setup(r => r.GetByIdAsync(board.Id, It.IsAny<CancellationToken>())).ReturnsAsync(board);
        _auth.Setup(a => a.CanAccessProjectAsync(It.IsAny<Guid>(), board.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _sut.CanUserAccessBoardAsync(Guid.NewGuid(), board.Id);

        result.Should().BeFalse();
    }

    // ─── 4: Board bulunamazsa false döner ─────────────────────────────────

    [Fact]
    public async Task CanUserAccessBoardAsync_BoardNotFound_ReturnsFalse()
    {
        _boardRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((BoardEntity?)null);

        var result = await _sut.CanUserAccessBoardAsync(Guid.NewGuid(), Guid.NewGuid());

        result.Should().BeFalse();
    }
}
