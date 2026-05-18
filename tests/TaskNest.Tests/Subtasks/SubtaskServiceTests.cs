using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Authorization;
using TaskNest.Application.DTOs.Subtask;
using TaskNest.Application.Mappings;
using TaskNest.Application.Subtasks;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
using SubtaskEntity = TaskNest.Core.Entities.Subtask;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Tests.Subtasks;

public class SubtaskServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly IMapper _mapper;
    private readonly SubtaskService _sut;

    private readonly Mock<ISubtaskRepository> _subtaskRepo;
    private readonly Mock<IGenericRepository<SubtaskEntity>> _subtaskGenericRepo;
    private readonly Mock<IGenericRepository<TaskItemEntity>> _taskRepo;

    public SubtaskServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _auth = new Mock<IWorkspaceAuthorizationService>();

        _subtaskRepo = new Mock<ISubtaskRepository>();
        _subtaskGenericRepo = new Mock<IGenericRepository<SubtaskEntity>>();
        _taskRepo = new Mock<IGenericRepository<TaskItemEntity>>();

        _uow.Setup(u => u.Subtasks).Returns(_subtaskRepo.Object);
        _uow.Setup(u => u.Repository<SubtaskEntity>()).Returns(_subtaskGenericRepo.Object);
        _uow.Setup(u => u.Repository<TaskItemEntity>()).Returns(_taskRepo.Object);

        _subtaskGenericRepo.Setup(r => r.AddAsync(It.IsAny<SubtaskEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SubtaskEntity e, CancellationToken _) => e);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<SubtaskMappingProfile>();
        });
        _mapper = config.CreateMapper();
        _sut = new SubtaskService(_uow.Object, _auth.Object, _mapper);
    }

    [Fact]
    public async Task CreateAsync_ValidTask_ReturnsSubtaskDto()
    {
        var task = new TaskItemEntity
        {
            Id = Guid.NewGuid(), ProjectId = Guid.NewGuid(),
            Title = "T", Position = 100m, CreatedByUserId = Guid.NewGuid(),
            Subtasks = new List<SubtaskEntity>(), TaskLabels = new List<TaskLabel>(),
            TimeEntries = new List<TimeEntry>(), Comments = new List<Comment>(),
            Attachments = new List<Attachment>(), ExternalUuid = Guid.NewGuid().ToString(),
            ListId = Guid.NewGuid()
        };

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);
        _subtaskRepo.Setup(r => r.GetMaxPositionInTaskAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((decimal?)null);

        var result = await _sut.CreateAsync(Guid.NewGuid(), new CreateSubtaskDto(task.Id, "Test sub"));

        result.Title.Should().Be("Test sub");
        result.Position.Should().Be(100m);
    }

    [Fact]
    public async Task CreateAsync_InvalidTask_ThrowsEntityNotFoundException()
    {
        _taskRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskItemEntity?)null);

        var act = async () => await _sut.CreateAsync(Guid.NewGuid(),
            new CreateSubtaskDto(Guid.NewGuid(), "T"));

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task CompleteAsync_True_SetsCompletedAt()
    {
        var projectId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var subtask = new SubtaskEntity { Id = Guid.NewGuid(), TaskItemId = taskId, Title = "S", Position = 100m };
        var task = new TaskItemEntity { Id = taskId, ProjectId = projectId, Title = "T", Position = 100m,
            CreatedByUserId = Guid.NewGuid(), Subtasks = new List<SubtaskEntity>(),
            TaskLabels = new List<TaskLabel>(), TimeEntries = new List<TimeEntry>(),
            Comments = new List<Comment>(), Attachments = new List<Attachment>(),
            ExternalUuid = Guid.NewGuid().ToString(), ListId = Guid.NewGuid() };

        _subtaskRepo.Setup(r => r.GetByIdAsync(subtask.Id, It.IsAny<CancellationToken>())).ReturnsAsync(subtask);
        _taskRepo.Setup(r => r.GetByIdAsync(taskId, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        await _sut.CompleteAsync(Guid.NewGuid(), subtask.Id, new CompleteSubtaskDto(true));

        _subtaskGenericRepo.Verify(r => r.Update(It.Is<SubtaskEntity>(s => s.IsCompleted && s.CompletedAt.HasValue)), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ValidSubtask_Removes()
    {
        var projectId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var subtask = new SubtaskEntity { Id = Guid.NewGuid(), TaskItemId = taskId, Title = "S", Position = 100m };
        var task = new TaskItemEntity { Id = taskId, ProjectId = projectId, Title = "T", Position = 100m,
            CreatedByUserId = Guid.NewGuid(), Subtasks = new List<SubtaskEntity>(),
            TaskLabels = new List<TaskLabel>(), TimeEntries = new List<TimeEntry>(),
            Comments = new List<Comment>(), Attachments = new List<Attachment>(),
            ExternalUuid = Guid.NewGuid().ToString(), ListId = Guid.NewGuid() };

        _subtaskRepo.Setup(r => r.GetByIdAsync(subtask.Id, It.IsAny<CancellationToken>())).ReturnsAsync(subtask);
        _taskRepo.Setup(r => r.GetByIdAsync(taskId, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        await _sut.DeleteAsync(Guid.NewGuid(), subtask.Id);

        _subtaskGenericRepo.Verify(r => r.Remove(It.IsAny<SubtaskEntity>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ValidSubtask_UpdatesTitle()
    {
        var projectId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var subtask = new SubtaskEntity { Id = Guid.NewGuid(), TaskItemId = taskId, Title = "Old", Position = 100m };
        var task = new TaskItemEntity { Id = taskId, ProjectId = projectId, Title = "T", Position = 100m,
            CreatedByUserId = Guid.NewGuid(), Subtasks = new List<SubtaskEntity>(),
            TaskLabels = new List<TaskLabel>(), TimeEntries = new List<TimeEntry>(),
            Comments = new List<Comment>(), Attachments = new List<Attachment>(),
            ExternalUuid = Guid.NewGuid().ToString(), ListId = Guid.NewGuid() };

        _subtaskRepo.Setup(r => r.GetByIdAsync(subtask.Id, It.IsAny<CancellationToken>())).ReturnsAsync(subtask);
        _taskRepo.Setup(r => r.GetByIdAsync(taskId, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), projectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        var result = await _sut.UpdateAsync(Guid.NewGuid(), subtask.Id, new UpdateSubtaskDto("New Title"));

        result.Title.Should().Be("New Title");
    }
}
