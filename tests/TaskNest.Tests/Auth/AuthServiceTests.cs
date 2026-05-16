using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Auth;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Mappings;
using TaskNest.Core.Constants;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
// Entity aliases â€” TaskNest.Tests.User namespace ile Ã§akÄ±ÅŸmayÄ± Ã¶nlemek iÃ§in
using BaseEntity = TaskNest.Core.Entities.BaseEntity;
using BoardEntity = TaskNest.Core.Entities.Board;
using InvitationTokenEntity = TaskNest.Core.Entities.InvitationToken;
using ProjectEntity = TaskNest.Core.Entities.Project;
using ProjectMemberEntity = TaskNest.Core.Entities.ProjectMember;
using RefreshTokenEntity = TaskNest.Core.Entities.RefreshToken;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;
using TenantEntity = TaskNest.Core.Entities.Tenant;
using UserEntity = TaskNest.Core.Entities.User;
using WorkspaceEntity = TaskNest.Core.Entities.Workspace;
using WorkspaceMemberEntity = TaskNest.Core.Entities.WorkspaceMember;

namespace TaskNest.Tests.Auth;

public class AuthServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IJwtTokenGenerator> _jwt;
    private readonly Mock<IPasswordHasher> _hasher;
    private readonly IMapper _mapper;
    private readonly AuthService _sut;

    // Specific repo mock'larÄ±
    private readonly Mock<IUserRepository> _userRepo;
    private readonly Mock<ITenantRepository> _tenantRepo;
    private readonly Mock<IGenericRepository<RefreshTokenEntity>> _refreshRepo;
    private readonly Mock<IGenericRepository<TenantEntity>> _tenantGenericRepo;
    private readonly Mock<IGenericRepository<UserEntity>> _userGenericRepo;
    private readonly Mock<IGenericRepository<WorkspaceEntity>> _wsRepo;
    private readonly Mock<IGenericRepository<WorkspaceMemberEntity>> _wsMemberRepo;
    private readonly Mock<IGenericRepository<ProjectEntity>> _projectRepo;
    private readonly Mock<IGenericRepository<ProjectMemberEntity>> _pmRepo;
    private readonly Mock<IGenericRepository<BoardEntity>> _boardRepo;
    private readonly Mock<IGenericRepository<TaskNest.Core.Entities.List>> _listRepo;
    private readonly Mock<IGenericRepository<TaskItemEntity>> _taskRepo;
    private readonly Mock<IGenericRepository<InvitationTokenEntity>> _invRepo;

    public AuthServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _jwt = new Mock<IJwtTokenGenerator>();
        _hasher = new Mock<IPasswordHasher>();

        _userRepo = new Mock<IUserRepository>();
        _tenantRepo = new Mock<ITenantRepository>();
        _refreshRepo = new Mock<IGenericRepository<RefreshTokenEntity>>();
        _tenantGenericRepo = new Mock<IGenericRepository<TenantEntity>>();
        _userGenericRepo = new Mock<IGenericRepository<UserEntity>>();
        _wsRepo = new Mock<IGenericRepository<WorkspaceEntity>>();
        _wsMemberRepo = new Mock<IGenericRepository<WorkspaceMemberEntity>>();
        _projectRepo = new Mock<IGenericRepository<ProjectEntity>>();
        _pmRepo = new Mock<IGenericRepository<ProjectMemberEntity>>();
        _boardRepo = new Mock<IGenericRepository<BoardEntity>>();
        _listRepo = new Mock<IGenericRepository<TaskNest.Core.Entities.List>>();
        _taskRepo = new Mock<IGenericRepository<TaskItemEntity>>();
        _invRepo = new Mock<IGenericRepository<InvitationTokenEntity>>();

        _uow.Setup(u => u.Users).Returns(_userRepo.Object);
        _uow.Setup(u => u.Tenants).Returns(_tenantRepo.Object);

        // Generic repo setup
        _uow.Setup(u => u.Repository<RefreshTokenEntity>()).Returns(_refreshRepo.Object);
        _uow.Setup(u => u.Repository<TenantEntity>()).Returns(_tenantGenericRepo.Object);
        _uow.Setup(u => u.Repository<UserEntity>()).Returns(_userGenericRepo.Object);
        _uow.Setup(u => u.Repository<WorkspaceEntity>()).Returns(_wsRepo.Object);
        _uow.Setup(u => u.Repository<WorkspaceMemberEntity>()).Returns(_wsMemberRepo.Object);
        _uow.Setup(u => u.Repository<ProjectEntity>()).Returns(_projectRepo.Object);
        _uow.Setup(u => u.Repository<ProjectMemberEntity>()).Returns(_pmRepo.Object);
        _uow.Setup(u => u.Repository<BoardEntity>()).Returns(_boardRepo.Object);
        _uow.Setup(u => u.Repository<TaskNest.Core.Entities.List>()).Returns(_listRepo.Object);
        _uow.Setup(u => u.Repository<TaskItemEntity>()).Returns(_taskRepo.Object);
        _uow.Setup(u => u.Repository<InvitationTokenEntity>()).Returns(_invRepo.Object);

        // AddAsync â€” entity'yi olduÄŸu gibi dÃ¶ndÃ¼r
        SetupAddAsync(_tenantGenericRepo);
        SetupAddAsync(_userGenericRepo);
        SetupAddAsync(_wsRepo);
        SetupAddAsync(_wsMemberRepo);
        SetupAddAsync(_projectRepo);
        SetupAddAsync(_pmRepo);
        SetupAddAsync(_boardRepo);
        SetupAddAsync(_listRepo);
        SetupAddAsync(_taskRepo);
        SetupAddAsync(_refreshRepo);
        SetupAddAsync(_invRepo);

        var config = new MapperConfiguration(cfg => cfg.AddProfile<AuthMappingProfile>());
        _mapper = config.CreateMapper();

        _sut = new AuthService(_uow.Object, _jwt.Object, _hasher.Object, _mapper);
    }

    private static void SetupAddAsync<T>(Mock<IGenericRepository<T>> repo) where T : BaseEntity =>
        repo.Setup(r => r.AddAsync(It.IsAny<T>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((T e, CancellationToken _) => e);

    // â”€â”€â”€ RegisterTenantAsync â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task RegisterTenantAsync_HappyPath_ReturnsTenantAndTokens()
    {
        // Arrange
        _tenantRepo.Setup(r => r.GetBySlugAsync("acme", It.IsAny<CancellationToken>()))
            .ReturnsAsync((TenantEntity?)null);
        _userRepo.Setup(r => r.GetByEmailAsync("founder@acme.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        _hasher.Setup(h => h.Hash("Strong123")).Returns("hashed_pw");
        _jwt.Setup(j => j.GenerateAccessToken(It.IsAny<UserEntity>())).Returns("access_token");
        _jwt.Setup(j => j.GenerateRefreshToken()).Returns("refresh_token");

        var dto = new RegisterTenantDto("Acme Inc", "acme", "founder@acme.com", "Strong123", "Ada", "Lovelace");

        // Act
        var result = await _sut.RegisterTenantAsync(dto);

        // Assert
        result.Tenant.Slug.Should().Be("acme");
        result.Tenant.CompanyName.Should().Be("Acme Inc");
        result.User.Email.Should().Be("founder@acme.com");
        result.User.TenantRole.Should().Be(TenantRoles.Owner);
        result.AccessToken.Should().Be("access_token");
        result.RefreshToken.Should().Be("refresh_token");

        _uow.Verify(u => u.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterTenantAsync_DuplicateSlug_ThrowsConflictException()
    {
        // Arrange
        var existingTenant = TestDataBuilder.BuildTenant("acme");
        _tenantRepo.Setup(r => r.GetBySlugAsync("acme", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingTenant);

        var dto = new RegisterTenantDto("Acme Inc", "acme", "founder@acme.com", "Strong123", "Ada", "Lovelace");

        // Act
        var act = async () => await _sut.RegisterTenantAsync(dto);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*acme*");
    }

    [Fact]
    public async Task RegisterTenantAsync_DuplicateEmail_ThrowsConflictException()
    {
        // Arrange
        _tenantRepo.Setup(r => r.GetBySlugAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TenantEntity?)null);
        var existingUser = TestDataBuilder.BuildUser(Guid.NewGuid(), "founder@acme.com");
        _userRepo.Setup(r => r.GetByEmailAsync("founder@acme.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        var dto = new RegisterTenantDto("Acme Inc", "acme", "founder@acme.com", "Strong123", "Ada", "Lovelace");

        // Act
        var act = async () => await _sut.RegisterTenantAsync(dto);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*founder@acme.com*");
    }

    [Fact]
    public async Task RegisterTenantAsync_TransactionFails_RollsBack()
    {
        // Arrange
        _tenantRepo.Setup(r => r.GetBySlugAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TenantEntity?)null);
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("DB error"));

        var dto = new RegisterTenantDto("Acme Inc", "acme", "founder@acme.com", "Strong123", "Ada", "Lovelace");

        // Act
        var act = async () => await _sut.RegisterTenantAsync(dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _uow.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // â”€â”€â”€ LoginAsync â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokens()
    {
        // Arrange
        var (tenant, user) = TestDataBuilder.BuildTenantWithOwner(email: "owner@example.com");
        user.PasswordHash = "hashed_pw";

        _userRepo.Setup(r => r.GetByEmailWithTenantAsync("owner@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("MyPass123", "hashed_pw")).Returns(true);
        _jwt.Setup(j => j.GenerateAccessToken(It.IsAny<UserEntity>())).Returns("access");
        _jwt.Setup(j => j.GenerateRefreshToken()).Returns("refresh");

        // Act
        var result = await _sut.LoginAsync(new LoginDto("owner@example.com", "MyPass123"));

        // Assert
        result.AccessToken.Should().Be("access");
        result.User.Email.Should().Be("owner@example.com");
        result.User.TenantRole.Should().Be(TenantRoles.Owner);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsUnauthorizedException()
    {
        // Arrange
        var (_, user) = TestDataBuilder.BuildTenantWithOwner(email: "owner@example.com");
        _userRepo.Setup(r => r.GetByEmailWithTenantAsync("owner@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

        // Act
        var act = async () => await _sut.LoginAsync(new LoginDto("owner@example.com", "WrongPass"));

        // Assert
        await act.Should().ThrowAsync<UnauthorizedException>()
            .Where(e => e.ErrorCode == "INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task LoginAsync_UserNotFound_ThrowsUnauthorizedException()
    {
        // Arrange
        _userRepo.Setup(r => r.GetByEmailWithTenantAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        // Act
        var act = async () => await _sut.LoginAsync(new LoginDto("nobody@example.com", "AnyPass1"));

        // Assert
        await act.Should().ThrowAsync<UnauthorizedException>()
            .Where(e => e.ErrorCode == "INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task LoginAsync_InactiveUser_ThrowsForbiddenException()
    {
        // Arrange
        var (tenant, user) = TestDataBuilder.BuildTenantWithOwner(email: "inactive@example.com");
        user.IsActive = false;
        user.PasswordHash = "hashed_pw";

        _userRepo.Setup(r => r.GetByEmailWithTenantAsync("inactive@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("MyPass123", "hashed_pw")).Returns(true);

        // Act
        var act = async () => await _sut.LoginAsync(new LoginDto("inactive@example.com", "MyPass123"));

        // Assert
        await act.Should().ThrowAsync<ForbiddenException>()
            .Where(e => e.ErrorCode == "ACCOUNT_INACTIVE");
    }

    // â”€â”€â”€ CreateInvitationAsync testleri â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    [Fact]
    public async Task CreateInvitationAsync_HappyPath_ReturnsTokenAndId()
    {
        // Arrange
        var (tenant, owner) = TestDataBuilder.BuildTenantWithOwner();
        _userRepo.Setup(r => r.GetByEmailAsync("new@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null); // Email mevcut deÄŸil

        _uow.Setup(u => u.Repository<UserEntity>()
            .FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);

        var invRepo = new Mock<IInvitationRepository>();
        invRepo.Setup(r => r.GetActiveByEmailAndTenantAsync("new@test.com", owner.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskNest.Core.Entities.InvitationToken?)null);
        _uow.Setup(u => u.Invitations).Returns(invRepo.Object);

        _jwt.Setup(j => j.GenerateRefreshToken()).Returns("raw_inv_token");

        var dto = new Application.DTOs.User.InviteUserDto("new@test.com", "Ada", "Lo", Core.Constants.TenantRoles.Member);

        // Act
        var result = await _sut.CreateInvitationAsync(dto, owner.Id);

        // Assert
        result.RawToken.Should().Be("raw_inv_token");
        result.Email.Should().Be("new@test.com");
    }

    [Fact]
    public async Task CreateInvitationAsync_DuplicateEmail_ThrowsConflictException()
    {
        // Arrange
        var (_, owner) = TestDataBuilder.BuildTenantWithOwner();
        _userRepo.Setup(r => r.GetByEmailAsync("existing@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestDataBuilder.BuildUser(owner.TenantId, "existing@test.com")); // Zaten var

        _uow.Setup(u => u.Repository<UserEntity>()
            .FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);

        var dto = new Application.DTOs.User.InviteUserDto("existing@test.com", "Ada", "Lo", Core.Constants.TenantRoles.Member);

        // Act
        var act = async () => await _sut.CreateInvitationAsync(dto, owner.Id);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .Where(e => e.ErrorCode == "USER_ALREADY_EXISTS");
    }

    [Fact]
    public async Task CreateInvitationAsync_ActiveInvitationExists_ThrowsConflictException()
    {
        // Arrange
        var (_, owner) = TestDataBuilder.BuildTenantWithOwner();
        _userRepo.Setup(r => r.GetByEmailAsync("pending@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        _uow.Setup(u => u.Repository<UserEntity>()
            .FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);

        var invRepo = new Mock<IInvitationRepository>();
        invRepo.Setup(r => r.GetActiveByEmailAndTenantAsync("pending@test.com", owner.TenantId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaskNest.Core.Entities.InvitationToken
            {
                Email = "pending@test.com",
                TenantId = owner.TenantId,
                ExpiresAt = DateTime.UtcNow.AddDays(3),
            }); // Aktif davet var
        _uow.Setup(u => u.Invitations).Returns(invRepo.Object);

        var dto = new Application.DTOs.User.InviteUserDto("pending@test.com", "Ada", "Lo", Core.Constants.TenantRoles.Member);

        // Act
        var act = async () => await _sut.CreateInvitationAsync(dto, owner.Id);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .Where(e => e.ErrorCode == "ACTIVE_INVITATION_EXISTS");
    }

    [Fact]
    public async Task ResendInvitationAsync_InvalidatesOldAndCreatesNew()
    {
        // Arrange
        var old = new TaskNest.Core.Entities.InvitationToken
        {
            Id = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            InvitedByUserId = Guid.NewGuid(),
            TokenHash = "old_hash",
            Email = "user@test.com",
            FirstName = "Ada",
            LastName = "Lo",
            TenantRole = Core.Constants.TenantRoles.Member,
            ExpiresAt = DateTime.UtcNow.AddDays(3),
            IsUsed = false,
        };

        _uow.Setup(u => u.Repository<TaskNest.Core.Entities.InvitationToken>()
            .FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<TaskNest.Core.Entities.InvitationToken, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(old);
        _uow.Setup(u => u.Repository<TaskNest.Core.Entities.InvitationToken>()
            .AddAsync(It.IsAny<TaskNest.Core.Entities.InvitationToken>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskNest.Core.Entities.InvitationToken e, CancellationToken _) => e);
        _jwt.Setup(j => j.GenerateRefreshToken()).Returns("new_raw_token");

        // Act
        var result = await _sut.ResendInvitationAsync(old.Id);

        // Assert
        result.RawToken.Should().Be("new_raw_token");
        old.IsUsed.Should().BeTrue(); // Eski token revoke edildi
    }
}

