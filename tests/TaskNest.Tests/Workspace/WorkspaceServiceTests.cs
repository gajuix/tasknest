using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Activity;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Authorization;
using TaskNest.Core.Enums;
using TaskNest.Application.DTOs.Workspace;
using TaskNest.Application.Mappings;
using TaskNest.Application.Workspace;
using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
using BoardEntity = TaskNest.Core.Entities.Board;
using ProjectEntity = TaskNest.Core.Entities.Project;
using UserEntity = TaskNest.Core.Entities.User;
using WorkspaceEntity = TaskNest.Core.Entities.Workspace;

namespace TaskNest.Tests.Workspace;

public class WorkspaceServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly Mock<IActivityLogger> _activityLogger;
    private readonly IMapper _mapper;
    private readonly WorkspaceService _sut;

    // Repository mock'larÄ±
    private readonly Mock<IUserRepository> _userRepo;
    private readonly Mock<IWorkspaceRepository> _wsRepo;
    private readonly Mock<IGenericRepository<WorkspaceEntity>> _wsGenericRepo;
    private readonly Mock<IGenericRepository<WorkspaceMember>> _wsMemberRepo;
    private readonly Mock<IGenericRepository<ProjectEntity>> _projectRepo;
    private readonly Mock<IGenericRepository<BoardEntity>> _boardRepo;
    private readonly Mock<IGenericRepository<TaskNest.Core.Entities.List>> _listRepo;
    private readonly Mock<IGenericRepository<TaskItem>> _taskRepo;

    public WorkspaceServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _auth = new Mock<IWorkspaceAuthorizationService>();
        _activityLogger = new Mock<IActivityLogger>();
        _activityLogger.Setup(a => a.LogAsync(It.IsAny<Guid>(), It.IsAny<ActivityAction>(),
            It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        _userRepo = new Mock<IUserRepository>();
        _wsRepo = new Mock<IWorkspaceRepository>();
        _wsGenericRepo = new Mock<IGenericRepository<WorkspaceEntity>>();
        _wsMemberRepo = new Mock<IGenericRepository<WorkspaceMember>>();
        _projectRepo = new Mock<IGenericRepository<ProjectEntity>>();
        _boardRepo = new Mock<IGenericRepository<BoardEntity>>();
        _listRepo = new Mock<IGenericRepository<TaskNest.Core.Entities.List>>();
        _taskRepo = new Mock<IGenericRepository<TaskItem>>();

        _uow.Setup(u => u.Users).Returns(_userRepo.Object);
        _uow.Setup(u => u.Workspaces).Returns(_wsRepo.Object);
        _uow.Setup(u => u.Repository<WorkspaceEntity>()).Returns(_wsGenericRepo.Object);
        _uow.Setup(u => u.Repository<WorkspaceMember>()).Returns(_wsMemberRepo.Object);
        _uow.Setup(u => u.Repository<ProjectEntity>()).Returns(_projectRepo.Object);
        _uow.Setup(u => u.Repository<BoardEntity>()).Returns(_boardRepo.Object);
        _uow.Setup(u => u.Repository<TaskNest.Core.Entities.List>()).Returns(_listRepo.Object);
        _uow.Setup(u => u.Repository<TaskItem>()).Returns(_taskRepo.Object);

        // Default AddAsync setups
        _wsGenericRepo.Setup(r => r.AddAsync(It.IsAny<WorkspaceEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorkspaceEntity e, CancellationToken _) => e);
        _wsMemberRepo.Setup(r => r.AddAsync(It.IsAny<WorkspaceMember>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorkspaceMember e, CancellationToken _) => e);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<WorkspaceMappingProfile>();
        });
        _mapper = config.CreateMapper();

        _sut = new WorkspaceService(_uow.Object, _auth.Object, _mapper, _activityLogger.Object);
    }

    // â”€â”€â”€ Test 1: Create happy path â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CreateAsync_ValidData_ReturnsWorkspaceDto()
    {
        // Arrange
        var (_, owner) = TestDataBuilder.BuildTenantWithOwner();
        _userRepo.Setup(r => r.GetByIdAsync(owner.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);
        _uow.Setup(u => u.Repository<UserEntity>().FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);
        _wsRepo.Setup(r => r.GetWithMembersAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorkspaceEntity?)null);

        var dto = new CreateWorkspaceDto("Eng Team", null, "#7C3AED");

        // Act
        var result = await _sut.CreateAsync(owner.Id, dto);

        // Assert
        result.Name.Should().Be("Eng Team");
        result.MyRole.Should().Be(MembershipRoles.Admin);
        _wsGenericRepo.Verify(r => r.AddAsync(It.IsAny<WorkspaceEntity>(), It.IsAny<CancellationToken>()), Times.Once);
        _wsMemberRepo.Verify(r => r.AddAsync(It.IsAny<WorkspaceMember>(), It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // â”€â”€â”€ Test 2: Create auto-adds creator as Admin â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CreateAsync_CreatorAutoAddedAsAdmin_MemberRoleIsAdmin()
    {
        // Arrange
        var (_, owner) = TestDataBuilder.BuildTenantWithOwner();
        _uow.Setup(u => u.Repository<UserEntity>().FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);
        _wsRepo.Setup(r => r.GetWithMembersAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorkspaceEntity?)null);

        WorkspaceMember? capturedMember = null;
        _wsMemberRepo.Setup(r => r.AddAsync(It.IsAny<WorkspaceMember>(), It.IsAny<CancellationToken>()))
            .Callback<WorkspaceMember, CancellationToken>((m, _) => capturedMember = m)
            .ReturnsAsync((WorkspaceMember e, CancellationToken _) => e);

        // Act
        await _sut.CreateAsync(owner.Id, new CreateWorkspaceDto("X", null));

        // Assert
        capturedMember.Should().NotBeNull();
        capturedMember!.Role.Should().Be(MembershipRoles.Admin);
        capturedMember.UserId.Should().Be(owner.Id);
    }

    // â”€â”€â”€ Test 3: Create â€” non-admin forbidden â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CreateAsync_NonAdmin_ThrowsForbiddenException()
    {
        // Arrange
        var (tenant, member) = TestDataBuilder.BuildTenantWithOwner();
        member.TenantRole = TenantRoles.Member;
        _uow.Setup(u => u.Repository<UserEntity>().FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(member);

        // Act
        var act = async () => await _sut.CreateAsync(member.Id, new CreateWorkspaceDto("X", null));

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .Where(e => e.ErrorCode == "INSUFFICIENT_PERMISSIONS");
    }

    // â”€â”€â”€ Test 4: GetById â€” access check enforced â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task GetByIdAsync_EnsureAccessCalled()
    {
        // Arrange
        var ws = TestDataBuilder.BuildWorkspace(Guid.NewGuid(), Guid.NewGuid());
        _auth.Setup(a => a.EnsureCanAccessWorkspaceAsync(It.IsAny<Guid>(), ws.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _wsRepo.Setup(r => r.GetWithMembersAsync(ws.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ws);

        // Act
        await _sut.GetByIdAsync(Guid.NewGuid(), ws.Id);

        // Assert
        _auth.Verify(a => a.EnsureCanAccessWorkspaceAsync(It.IsAny<Guid>(), ws.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    // â”€â”€â”€ Test 5: Delete â€” has active projects without force â†’ 422 â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task DeleteAsync_HasActiveProjects_WithoutForce_ThrowsBusinessRuleException()
    {
        // Arrange
        var wsId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanManageWorkspaceAsync(It.IsAny<Guid>(), wsId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var ws = TestDataBuilder.BuildWorkspace(Guid.NewGuid(), Guid.NewGuid());
        ws.Id = wsId;
        _wsRepo.Setup(r => r.GetByIdAsync(wsId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ws);

        _projectRepo.Setup(r => r.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<ProjectEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var act = async () => await _sut.DeleteAsync(Guid.NewGuid(), wsId, force: false);

        // Assert
        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "WORKSPACE_HAS_ACTIVE_PROJECTS");
    }

    // â”€â”€â”€ Test 6: Delete â€” force=true cascades â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task DeleteAsync_ForceTrue_CascadesAndDeletes()
    {
        // Arrange
        var wsId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanManageWorkspaceAsync(It.IsAny<Guid>(), wsId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var ws = TestDataBuilder.BuildWorkspace(Guid.NewGuid(), Guid.NewGuid());
        ws.Id = wsId;
        _wsRepo.Setup(r => r.GetByIdAsync(wsId, It.IsAny<CancellationToken>())).ReturnsAsync(ws);

        _projectRepo.Setup(r => r.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<ProjectEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _projectRepo.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<ProjectEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ProjectEntity>());
        _wsGenericRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ws);

        // Act
        await _sut.DeleteAsync(Guid.NewGuid(), wsId, force: true);

        // Assert
        _wsGenericRepo.Verify(r => r.Remove(It.IsAny<WorkspaceEntity>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // â”€â”€â”€ Test 7: AddMember â€” already member â†’ 409 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task AddMemberAsync_AlreadyMember_ThrowsConflictException()
    {
        // Arrange
        var wsId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanManageWorkspaceAsync(It.IsAny<Guid>(), wsId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _userRepo.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestDataBuilder.BuildUser(Guid.NewGuid(), "user@test.com"));

        var existingMembership = new WorkspaceMember { WorkspaceId = wsId, UserId = userId };
        _wsRepo.Setup(r => r.GetMembershipAsync(wsId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingMembership);

        // Act
        var act = async () => await _sut.AddMemberAsync(Guid.NewGuid(), wsId,
            new AddWorkspaceMemberDto(userId, MembershipRoles.Member));

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .Where(e => e.ErrorCode == "ALREADY_MEMBER");
    }

    // â”€â”€â”€ Test 8: RemoveMember â€” last admin â†’ 422 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task RemoveMemberAsync_LastAdmin_ThrowsBusinessRuleException()
    {
        // Arrange
        var wsId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanManageWorkspaceAsync(It.IsAny<Guid>(), wsId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var membership = new WorkspaceMember { WorkspaceId = wsId, UserId = adminId, Role = MembershipRoles.Admin };
        _wsRepo.Setup(r => r.GetMembershipAsync(wsId, adminId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(membership);

        _wsRepo.Setup(r => r.GetAdminCountAsync(wsId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1); // Son admin

        // Act
        var act = async () => await _sut.RemoveMemberAsync(Guid.NewGuid(), wsId, adminId);

        // Assert
        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "CANNOT_REMOVE_LAST_ADMIN");
    }
}

