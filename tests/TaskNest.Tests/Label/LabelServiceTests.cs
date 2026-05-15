using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Authorization;
using TaskNest.Application.DTOs.Label;
using TaskNest.Application.Labels;
using TaskNest.Application.Mappings;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using LabelEntity = TaskNest.Core.Entities.Label;

namespace TaskNest.Tests.Label;

public class LabelServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly IMapper _mapper;
    private readonly LabelService _sut;

    private readonly Mock<ILabelRepository> _labelRepo;
    private readonly Mock<IGenericRepository<LabelEntity>> _labelGenericRepo;

    public LabelServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _auth = new Mock<IWorkspaceAuthorizationService>();

        _labelRepo = new Mock<ILabelRepository>();
        _labelGenericRepo = new Mock<IGenericRepository<LabelEntity>>();

        _uow.Setup(u => u.Labels).Returns(_labelRepo.Object);
        _uow.Setup(u => u.Repository<LabelEntity>()).Returns(_labelGenericRepo.Object);

        _labelGenericRepo.Setup(r => r.AddAsync(It.IsAny<LabelEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((LabelEntity e, CancellationToken _) => e);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<LabelMappingProfile>();
        });
        _mapper = config.CreateMapper();
        _sut = new LabelService(_uow.Object, _auth.Object, _mapper);
    }

    [Fact]
    public async Task CreateAsync_ValidLabel_ReturnsDto()
    {
        var projectId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _labelRepo.Setup(r => r.ExistsByNameAsync(projectId, "Bug", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _sut.CreateAsync(Guid.NewGuid(),
            new CreateLabelDto(projectId, "Bug", "#EF4444"));

        result.Name.Should().Be("Bug");
        result.Color.Should().Be("#EF4444");
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_ThrowsConflictException()
    {
        var projectId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _labelRepo.Setup(r => r.ExistsByNameAsync(projectId, "Bug", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = async () => await _sut.CreateAsync(Guid.NewGuid(),
            new CreateLabelDto(projectId, "Bug", "#EF4444"));

        await act.Should().ThrowAsync<ConflictException>()
            .Where(e => e.ErrorCode == "DUPLICATE_LABEL_NAME");
    }

    [Fact]
    public async Task DeleteAsync_ManageCheckCalled()
    {
        var projectId = Guid.NewGuid();
        var label = new LabelEntity { Id = Guid.NewGuid(), ProjectId = projectId, Name = "Bug", Color = "#EF4444" };

        _labelRepo.Setup(r => r.GetByIdAsync(label.Id, It.IsAny<CancellationToken>())).ReturnsAsync(label);
        _auth.Setup(a => a.EnsureCanManageProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _sut.DeleteAsync(Guid.NewGuid(), label.Id);

        _auth.Verify(a => a.EnsureCanManageProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()), Times.Once);
        _labelGenericRepo.Verify(r => r.Remove(It.IsAny<LabelEntity>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_DuplicateNameForOther_ThrowsConflictException()
    {
        var projectId = Guid.NewGuid();
        var label = new LabelEntity { Id = Guid.NewGuid(), ProjectId = projectId, Name = "Bug", Color = "#EF4444" };

        _labelRepo.Setup(r => r.GetByIdAsync(label.Id, It.IsAny<CancellationToken>())).ReturnsAsync(label);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _labelRepo.Setup(r => r.ExistsByNameAsync(projectId, "Feature", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true); // "Feature" adında başka etiket var

        var act = async () => await _sut.UpdateAsync(Guid.NewGuid(), label.Id,
            new UpdateLabelDto("Feature", "#3B82F6"));

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task GetByProjectAsync_AccessCheckCalled()
    {
        var projectId = Guid.NewGuid();
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _labelRepo.Setup(r => r.GetByProjectAsync(projectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LabelEntity>());

        await _sut.GetByProjectAsync(Guid.NewGuid(), projectId);

        _auth.Verify(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
