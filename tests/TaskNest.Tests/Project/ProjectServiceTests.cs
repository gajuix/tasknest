using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Activity;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Authorization;
using TaskNest.Core.Enums;
using TaskNest.Application.DTOs.Project;
using TaskNest.Application.Mappings;
using TaskNest.Application.Project;
using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
using BoardEntity = TaskNest.Core.Entities.Board;
using ProjectEntity = TaskNest.Core.Entities.Project;
using UserEntity = TaskNest.Core.Entities.User;
using WorkspaceEntity = TaskNest.Core.Entities.Workspace;

namespace TaskNest.Tests.Project;

public class ProjectServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly Mock<IActivityLogger> _activityLogger;
    private readonly IMapper _mapper;
    private readonly ProjectService _sut;

    private readonly Mock<IUserRepository> _userRepo;
    private readonly Mock<IWorkspaceRepository> _wsRepo;
    private readonly Mock<IProjectRepository> _projectRepo;
    private readonly Mock<ITaskRepository> _taskRepo;
    private readonly Mock<IGenericRepository<ProjectEntity>> _projectGenericRepo;
    private readonly Mock<IGenericRepository<ProjectMember>> _pmRepo;
    private readonly Mock<IGenericRepository<WorkspaceEntity>> _wsGenericRepo;
    private readonly Mock<IGenericRepository<BoardEntity>> _boardRepo;
    private readonly Mock<IGenericRepository<TaskNest.Core.Entities.List>> _listRepo;
    private readonly Mock<IGenericRepository<TaskItem>> _taskItemRepo;

    public ProjectServiceTests()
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
        _projectRepo = new Mock<IProjectRepository>();
        _taskRepo = new Mock<ITaskRepository>();
        _projectGenericRepo = new Mock<IGenericRepository<ProjectEntity>>();
        _pmRepo = new Mock<IGenericRepository<ProjectMember>>();
        _wsGenericRepo = new Mock<IGenericRepository<WorkspaceEntity>>();
        _boardRepo = new Mock<IGenericRepository<BoardEntity>>();
        _listRepo = new Mock<IGenericRepository<TaskNest.Core.Entities.List>>();
        _taskItemRepo = new Mock<IGenericRepository<TaskItem>>();

        _uow.Setup(u => u.Users).Returns(_userRepo.Object);
        _uow.Setup(u => u.Workspaces).Returns(_wsRepo.Object);
        _uow.Setup(u => u.Projects).Returns(_projectRepo.Object);
        _uow.Setup(u => u.Tasks).Returns(_taskRepo.Object);
        _uow.Setup(u => u.Repository<ProjectEntity>()).Returns(_projectGenericRepo.Object);
        _uow.Setup(u => u.Repository<ProjectMember>()).Returns(_pmRepo.Object);
        _uow.Setup(u => u.Repository<WorkspaceEntity>()).Returns(_wsGenericRepo.Object);
        _uow.Setup(u => u.Repository<BoardEntity>()).Returns(_boardRepo.Object);
        _uow.Setup(u => u.Repository<TaskNest.Core.Entities.List>()).Returns(_listRepo.Object);
        _uow.Setup(u => u.Repository<TaskItem>()).Returns(_taskItemRepo.Object);

        _projectGenericRepo.Setup(r => r.AddAsync(It.IsAny<ProjectEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectEntity e, CancellationToken _) => e);
        _pmRepo.Setup(r => r.AddAsync(It.IsAny<ProjectMember>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ProjectMember e, CancellationToken _) => e);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<WorkspaceMappingProfile>();
            cfg.AddProfile<ProjectMappingProfile>();
        });
        _mapper = config.CreateMapper();

        _sut = new ProjectService(_uow.Object, _auth.Object, _mapper, _activityLogger.Object);
    }

    // â”€â”€â”€ Test 1: Create happy path â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CreateAsync_ValidData_ReturnsProjectDto()
    {
        // Arrange
        var (tenant, owner) = TestDataBuilder.BuildTenantWithOwner();
        var ws = TestDataBuilder.BuildWorkspace(tenant.Id, owner.Id);

        _auth.Setup(a => a.EnsureCanAccessWorkspaceAsync(owner.Id, ws.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _wsGenericRepo.Setup(r => r.GetByIdAsync(ws.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ws);
        _uow.Setup(u => u.Repository<UserEntity>().FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);
        _projectRepo.Setup(r => r.GetMembershipAsync(It.IsAny<Guid>(), owner.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProjectMember { Role = MembershipRoles.Admin });

        var dto = new CreateProjectDto(ws.Id, "My Project");

        // Act
        var result = await _sut.CreateAsync(owner.Id, dto);

        // Assert
        result.Name.Should().Be("My Project");
        result.MyRole.Should().Be(MembershipRoles.Admin);
        result.TaskCount.Should().Be(0);
    }

    // â”€â”€â”€ Test 2: Create auto-adds creator as Admin â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CreateAsync_CreatorAutoAddedAsAdmin()
    {
        // Arrange
        var (tenant, owner) = TestDataBuilder.BuildTenantWithOwner();
        var ws = TestDataBuilder.BuildWorkspace(tenant.Id, owner.Id);

        _auth.Setup(a => a.EnsureCanAccessWorkspaceAsync(owner.Id, ws.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _wsGenericRepo.Setup(r => r.GetByIdAsync(ws.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ws);
        _uow.Setup(u => u.Repository<UserEntity>().FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);
        _projectRepo.Setup(r => r.GetMembershipAsync(It.IsAny<Guid>(), owner.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProjectMember { Role = MembershipRoles.Admin });

        ProjectMember? captured = null;
        _pmRepo.Setup(r => r.AddAsync(It.IsAny<ProjectMember>(), It.IsAny<CancellationToken>()))
            .Callback<ProjectMember, CancellationToken>((m, _) => captured = m)
            .ReturnsAsync((ProjectMember e, CancellationToken _) => e);

        // Act
        await _sut.CreateAsync(owner.Id, new CreateProjectDto(ws.Id, "P"));

        // Assert
        captured.Should().NotBeNull();
        captured!.Role.Should().Be(MembershipRoles.Admin);
        captured.UserId.Should().Be(owner.Id);
    }

    // â”€â”€â”€ Test 3: GetById access check â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task GetByIdAsync_EnsureAccessCalled()
    {
        // Arrange
        var project = TestDataBuilder.BuildProject(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), project.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _projectRepo.Setup(r => r.GetWithMembersAsync(project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);

        // Act
        await _sut.GetByIdAsync(Guid.NewGuid(), project.Id);

        // Assert
        _auth.Verify(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), project.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    // â”€â”€â”€ Test 4: Update status transition â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task UpdateAsync_StatusChange_Succeeds()
    {
        // Arrange
        var project = TestDataBuilder.BuildProject(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var (_, owner) = TestDataBuilder.BuildTenantWithOwner();
        owner.Id = project.CreatedByUserId;
        var ws = TestDataBuilder.BuildWorkspace(project.TenantId, owner.Id);
        project.Workspace = ws;

        _auth.Setup(a => a.EnsureCanManageProjectAsync(owner.Id, project.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        _wsGenericRepo.Setup(r => r.GetByIdAsync(project.WorkspaceId, It.IsAny<CancellationToken>())).ReturnsAsync(ws);
        _taskRepo.Setup(r => r.GetCountsByProjectAsync(project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((5, 3));
        _uow.Setup(u => u.Repository<UserEntity>().FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);
        _projectRepo.Setup(r => r.GetMembershipAsync(project.Id, owner.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProjectMember { Role = MembershipRoles.Admin });

        var updateDto = new UpdateProjectDto("Updated", null, "#7C3AED", null, "Completed", null, null);

        // Act
        var result = await _sut.UpdateAsync(owner.Id, project.Id, updateDto);

        // Assert
        result.Status.Should().Be("Completed");
        result.TaskCount.Should().Be(5);
        result.CompletedTaskCount.Should().Be(3);
    }

    // â”€â”€â”€ Test 5: Delete â€” has open tasks without force â†’ 422 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task DeleteAsync_HasOpenTasks_WithoutForce_ThrowsBusinessRuleException()
    {
        // Arrange
        var project = TestDataBuilder.BuildProject(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        _auth.Setup(a => a.EnsureCanManageProjectAsync(It.IsAny<Guid>(), project.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        _projectRepo.Setup(r => r.HasOpenTasksAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        var act = async () => await _sut.DeleteAsync(Guid.NewGuid(), project.Id, force: false);

        // Assert
        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "PROJECT_HAS_OPEN_TASKS");
    }

    // â”€â”€â”€ Test 6: Delete â€” force=true cascades â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task DeleteAsync_ForceTrue_CascadesAndDeletes()
    {
        // Arrange
        var project = TestDataBuilder.BuildProject(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        _auth.Setup(a => a.EnsureCanManageProjectAsync(It.IsAny<Guid>(), project.Id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _projectRepo.Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(project);
        _projectRepo.Setup(r => r.HasOpenTasksAsync(project.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _boardRepo.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<BoardEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<BoardEntity>());

        // Act
        await _sut.DeleteAsync(Guid.NewGuid(), project.Id, force: true);

        // Assert
        _projectGenericRepo.Verify(r => r.Remove(It.IsAny<ProjectEntity>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // â”€â”€â”€ Test 7: AddMember â€” already member â†’ 409 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task AddMemberAsync_AlreadyMember_ThrowsConflictException()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanManageProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _userRepo.Setup(r => r.GetByIdAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestDataBuilder.BuildUser(Guid.NewGuid(), "u@t.com"));
        _projectRepo.Setup(r => r.GetMembershipAsync(projectId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProjectMember { ProjectId = projectId, UserId = userId });

        // Act
        var act = async () => await _sut.AddMemberAsync(Guid.NewGuid(), projectId,
            new AddProjectMemberDto(userId, MembershipRoles.Member));

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .Where(e => e.ErrorCode == "ALREADY_MEMBER");
    }

    // â”€â”€â”€ Test 8: RemoveMember â€” user has open tasks â†’ 422 â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task RemoveMemberAsync_UserHasOpenTasks_ThrowsBusinessRuleException()
    {
        // Arrange
        var projectId = Guid.NewGuid();
        var targetUserId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanManageProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var membership = new ProjectMember { ProjectId = projectId, UserId = targetUserId, Role = MembershipRoles.Member };
        _projectRepo.Setup(r => r.GetMembershipAsync(projectId, targetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(membership);

        _taskItemRepo.Setup(r => r.AnyAsync(It.IsAny<System.Linq.Expressions.Expression<Func<TaskItem, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true); // AÃ§Ä±k gÃ¶revleri var

        // Act
        var act = async () => await _sut.RemoveMemberAsync(Guid.NewGuid(), projectId, targetUserId);

        // Assert
        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "USER_HAS_OPEN_TASKS");
    }
}

