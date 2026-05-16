using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.DTOs.User;
using TaskNest.Application.Mappings;
using TaskNest.Application.Users;
using TaskNest.Core.Constants;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
using UserEntity = TaskNest.Core.Entities.User;

namespace TaskNest.Tests.User;

public class UserServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly IMapper _mapper;
    private readonly UserService _sut;

    private readonly Mock<IUserRepository> _userRepo;
    private readonly Mock<IGenericRepository<UserEntity>> _userGenericRepo;

    public UserServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _userRepo = new Mock<IUserRepository>();
        _userGenericRepo = new Mock<IGenericRepository<UserEntity>>();

        _uow.Setup(u => u.Users).Returns(_userRepo.Object);
        _uow.Setup(u => u.Repository<UserEntity>()).Returns(_userGenericRepo.Object);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<UserMappingProfile>();
        });
        _mapper = config.CreateMapper();
        _sut = new UserService(_uow.Object, _mapper);
    }

    // Helper: Owner user
    private (Mock<IUnitOfWork>, UserEntity) SetupOwner()
    {
        var (tenant, owner) = TestDataBuilder.BuildTenantWithOwner();
        _userGenericRepo.Setup(r => r.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);
        return (_uow, owner);
    }

    // ─── 1: GetPagedAsync happy path ──────────────────────────────────────

    [Fact]
    public async Task GetPagedAsync_ReturnsPagedResult()
    {
        var users = new List<UserEntity>
        {
            TestDataBuilder.BuildUser(Guid.NewGuid(), "a@test.com"),
            TestDataBuilder.BuildUser(Guid.NewGuid(), "b@test.com"),
        };
        _userRepo.Setup(r => r.GetPagedAsync(1, 20, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync((users, 2));

        var result = await _sut.GetPagedAsync(Guid.NewGuid(), 1, 20, null, null, null);

        result.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
        result.TotalPages.Should().Be(1);
    }

    // ─── 2: GetById — cross-tenant → 404 ──────────────────────────────────

    [Fact]
    public async Task GetByIdAsync_CrossTenant_ThrowsEntityNotFoundException()
    {
        // Global query filter cross-tenant kullanıcıyı filtreler → null döner
        _userRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserEntity?)null);

        var act = async () => await _sut.GetByIdAsync(Guid.NewGuid(), Guid.NewGuid());

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    // ─── 3: Update happy path ─────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_ValidData_UpdatesUser()
    {
        var (_, owner) = SetupOwner();
        var target = TestDataBuilder.BuildUser(owner.TenantId, "member@test.com", TenantRoles.Member);

        _userRepo.Setup(r => r.GetByIdAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);

        var dto = new UpdateUserDto("Ada", "Updated", TenantRoles.Member, true);
        var result = await _sut.UpdateAsync(owner.Id, target.Id, dto);

        result.FirstName.Should().Be("Ada");
        result.LastName.Should().Be("Updated");
    }

    // ─── 4: Update — non-Owner → 403 ──────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_NonOwner_ThrowsForbiddenException()
    {
        var (tenant, member) = TestDataBuilder.BuildTenantWithOwner();
        member.TenantRole = TenantRoles.Member;
        _userGenericRepo.Setup(r => r.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<UserEntity, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync(member);

        var act = async () => await _sut.UpdateAsync(
            member.Id, Guid.NewGuid(), new UpdateUserDto("A", "B", TenantRoles.Member, true));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // ─── 5: Update — demote last Owner → 422 ──────────────────────────────

    [Fact]
    public async Task UpdateAsync_DemoteLastOwner_ThrowsBusinessRuleException()
    {
        var (_, owner) = SetupOwner();
        _userRepo.Setup(r => r.GetByIdAsync(owner.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner); // Target is also Owner
        _userRepo.Setup(r => r.CountOwnersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1); // Son Owner

        var dto = new UpdateUserDto("Ada", "Lo", TenantRoles.Member, true); // Demote!

        var act = async () => await _sut.UpdateAsync(owner.Id, owner.Id, dto);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "CANNOT_DEMOTE_LAST_OWNER");
    }

    // ─── 6: Update — deactivate last Owner → 422 ──────────────────────────

    [Fact]
    public async Task UpdateAsync_DeactivateLastOwner_ThrowsBusinessRuleException()
    {
        var (_, owner) = SetupOwner();
        _userRepo.Setup(r => r.GetByIdAsync(owner.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);
        _userRepo.Setup(r => r.CountOwnersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var dto = new UpdateUserDto("Ada", "Lo", TenantRoles.Owner, false); // Deactivate!

        var act = async () => await _sut.UpdateAsync(owner.Id, owner.Id, dto);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "CANNOT_DEACTIVATE_LAST_OWNER");
    }

    // ─── 7: Delete happy path (no open tasks) ─────────────────────────────

    [Fact]
    public async Task DeleteAsync_ValidUser_SoftDeletes()
    {
        var (_, owner) = SetupOwner();
        var target = TestDataBuilder.BuildUser(owner.TenantId, "member@test.com", TenantRoles.Member);

        _userRepo.Setup(r => r.GetByIdAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        _userRepo.Setup(r => r.HasOpenTasksAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _userRepo.Setup(r => r.HasSoleProjectAdminAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await _sut.DeleteAsync(owner.Id, target.Id);

        _userGenericRepo.Verify(r => r.Remove(It.IsAny<UserEntity>()), Times.Once);
    }

    // ─── 8: Delete — last Owner → 422 ─────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_LastOwner_ThrowsBusinessRuleException()
    {
        var (_, owner) = SetupOwner();
        _userRepo.Setup(r => r.GetByIdAsync(owner.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(owner);
        _userRepo.Setup(r => r.CountOwnersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var act = async () => await _sut.DeleteAsync(owner.Id, owner.Id);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "CANNOT_DELETE_LAST_OWNER");
    }

    // ─── 9: Delete — user has open tasks → 422 ────────────────────────────

    [Fact]
    public async Task DeleteAsync_UserHasOpenTasks_ThrowsBusinessRuleException()
    {
        var (_, owner) = SetupOwner();
        var target = TestDataBuilder.BuildUser(owner.TenantId, "member@t.com", TenantRoles.Member);

        _userRepo.Setup(r => r.GetByIdAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        _userRepo.Setup(r => r.HasOpenTasksAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true); // Açık görevler var

        var act = async () => await _sut.DeleteAsync(owner.Id, target.Id);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "USER_HAS_OPEN_TASKS");
    }

    // ─── 10: Delete — user has sole ownerships → 422 ──────────────────────

    [Fact]
    public async Task DeleteAsync_UserHasSoleOwnerships_ThrowsBusinessRuleException()
    {
        var (_, owner) = SetupOwner();
        var target = TestDataBuilder.BuildUser(owner.TenantId, "admin@t.com", TenantRoles.Admin);

        _userRepo.Setup(r => r.GetByIdAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(target);
        _userRepo.Setup(r => r.HasOpenTasksAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _userRepo.Setup(r => r.HasSoleProjectAdminAsync(target.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true); // Tek admin olduğu proje var

        var act = async () => await _sut.DeleteAsync(owner.Id, target.Id);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "USER_HAS_SOLE_OWNERSHIPS");
    }
}
