using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Auth;
using TaskNest.Application.Auth.DTOs;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
using BoardEntity = TaskNest.Core.Entities.Board;
using ProjectEntity = TaskNest.Core.Entities.Project;
using WorkspaceEntity = TaskNest.Core.Entities.Workspace;

namespace TaskNest.Tests.Auth;

public class AuthServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IJwtTokenGenerator> _jwt;
    private readonly Mock<IPasswordHasher> _hasher;
    private readonly IMapper _mapper;
    private readonly AuthService _sut;

    // Specific repo mock'ları
    private readonly Mock<IUserRepository> _userRepo;
    private readonly Mock<ITenantRepository> _tenantRepo;
    private readonly Mock<IGenericRepository<RefreshToken>> _refreshRepo;
    private readonly Mock<IGenericRepository<Tenant>> _tenantGenericRepo;
    private readonly Mock<IGenericRepository<User>> _userGenericRepo;
    private readonly Mock<IGenericRepository<WorkspaceEntity>> _wsRepo;
    private readonly Mock<IGenericRepository<WorkspaceMember>> _wsMemberRepo;
    private readonly Mock<IGenericRepository<ProjectEntity>> _projectRepo;
    private readonly Mock<IGenericRepository<ProjectMember>> _pmRepo;
    private readonly Mock<IGenericRepository<BoardEntity>> _boardRepo;
    private readonly Mock<IGenericRepository<TaskNest.Core.Entities.List>> _listRepo;
    private readonly Mock<IGenericRepository<TaskItem>> _taskRepo;
    private readonly Mock<IGenericRepository<InvitationToken>> _invRepo;

    public AuthServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _jwt = new Mock<IJwtTokenGenerator>();
        _hasher = new Mock<IPasswordHasher>();

        _userRepo = new Mock<IUserRepository>();
        _tenantRepo = new Mock<ITenantRepository>();
        _refreshRepo = new Mock<IGenericRepository<RefreshToken>>();
        _tenantGenericRepo = new Mock<IGenericRepository<Tenant>>();
        _userGenericRepo = new Mock<IGenericRepository<User>>();
        _wsRepo = new Mock<IGenericRepository<WorkspaceEntity>>();
        _wsMemberRepo = new Mock<IGenericRepository<WorkspaceMember>>();
        _projectRepo = new Mock<IGenericRepository<ProjectEntity>>();
        _pmRepo = new Mock<IGenericRepository<ProjectMember>>();
        _boardRepo = new Mock<IGenericRepository<BoardEntity>>();
        _listRepo = new Mock<IGenericRepository<TaskNest.Core.Entities.List>>();
        _taskRepo = new Mock<IGenericRepository<TaskItem>>();
        _invRepo = new Mock<IGenericRepository<InvitationToken>>();

        _uow.Setup(u => u.Users).Returns(_userRepo.Object);
        _uow.Setup(u => u.Tenants).Returns(_tenantRepo.Object);

        // Generic repo setup
        _uow.Setup(u => u.Repository<RefreshToken>()).Returns(_refreshRepo.Object);
        _uow.Setup(u => u.Repository<Tenant>()).Returns(_tenantGenericRepo.Object);
        _uow.Setup(u => u.Repository<User>()).Returns(_userGenericRepo.Object);
        _uow.Setup(u => u.Repository<WorkspaceEntity>()).Returns(_wsRepo.Object);
        _uow.Setup(u => u.Repository<WorkspaceMember>()).Returns(_wsMemberRepo.Object);
        _uow.Setup(u => u.Repository<ProjectEntity>()).Returns(_projectRepo.Object);
        _uow.Setup(u => u.Repository<ProjectMember>()).Returns(_pmRepo.Object);
        _uow.Setup(u => u.Repository<BoardEntity>()).Returns(_boardRepo.Object);
        _uow.Setup(u => u.Repository<TaskNest.Core.Entities.List>()).Returns(_listRepo.Object);
        _uow.Setup(u => u.Repository<TaskItem>()).Returns(_taskRepo.Object);
        _uow.Setup(u => u.Repository<InvitationToken>()).Returns(_invRepo.Object);

        // AddAsync — entity'yi olduğu gibi döndür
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

    // ─── RegisterTenantAsync ───────────────────────────────────────────────

    [Fact]
    public async Task RegisterTenantAsync_HappyPath_ReturnsTenantAndTokens()
    {
        // Arrange
        _tenantRepo.Setup(r => r.GetBySlugAsync("acme", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Tenant?)null);
        _userRepo.Setup(r => r.GetByEmailAsync("founder@acme.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _hasher.Setup(h => h.Hash("Strong123")).Returns("hashed_pw");
        _jwt.Setup(j => j.GenerateAccessToken(It.IsAny<User>())).Returns("access_token");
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
            .ReturnsAsync((Tenant?)null);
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
            .ReturnsAsync((Tenant?)null);
        _userRepo.Setup(r => r.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("DB error"));

        var dto = new RegisterTenantDto("Acme Inc", "acme", "founder@acme.com", "Strong123", "Ada", "Lovelace");

        // Act
        var act = async () => await _sut.RegisterTenantAsync(dto);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _uow.Verify(u => u.RollbackAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── LoginAsync ───────────────────────────────────────────────────────

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokens()
    {
        // Arrange
        var (tenant, user) = TestDataBuilder.BuildTenantWithOwner(email: "owner@example.com");
        user.PasswordHash = "hashed_pw";

        _userRepo.Setup(r => r.GetByEmailWithTenantAsync("owner@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("MyPass123", "hashed_pw")).Returns(true);
        _jwt.Setup(j => j.GenerateAccessToken(user)).Returns("access");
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
            .ReturnsAsync((User?)null);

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
}
