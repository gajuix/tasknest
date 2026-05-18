using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Authorization;
using TaskNest.Application.DTOs.TimeEntry;
using TaskNest.Application.Mappings;
using TaskNest.Application.TimeEntries;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Tests.TimeEntries;

public class TimeEntryServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly IMapper _mapper;
    private readonly TimeEntryService _sut;

    private readonly Mock<ITimeEntryRepository> _timeEntryRepo;
    private readonly Mock<IGenericRepository<TimeEntry>> _timeEntryGenericRepo;
    private readonly Mock<IGenericRepository<TaskItemEntity>> _taskRepo;

    public TimeEntryServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _auth = new Mock<IWorkspaceAuthorizationService>();

        _timeEntryRepo = new Mock<ITimeEntryRepository>();
        _timeEntryGenericRepo = new Mock<IGenericRepository<TimeEntry>>();
        _taskRepo = new Mock<IGenericRepository<TaskItemEntity>>();

        _uow.Setup(u => u.TimeEntries).Returns(_timeEntryRepo.Object);
        _uow.Setup(u => u.Repository<TimeEntry>()).Returns(_timeEntryGenericRepo.Object);
        _uow.Setup(u => u.Repository<TaskItemEntity>()).Returns(_taskRepo.Object);

        _timeEntryGenericRepo.Setup(r => r.AddAsync(It.IsAny<TimeEntry>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TimeEntry e, CancellationToken _) => e);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<TimeEntryMappingProfile>();
        });
        _mapper = config.CreateMapper();
        _sut = new TimeEntryService(_uow.Object, _auth.Object, _mapper);
    }

    private TaskItemEntity MakeTask(Guid projectId = default) => new()
    {
        Id = Guid.NewGuid(), ProjectId = projectId == default ? Guid.NewGuid() : projectId,
        Title = "T", Position = 100m, ListId = Guid.NewGuid(), CreatedByUserId = Guid.NewGuid(),
        Subtasks = new List<Subtask>(), TaskLabels = new List<TaskLabel>(),
        TimeEntries = new List<TimeEntry>(), Comments = new List<Comment>(),
        Attachments = new List<Attachment>(), ExternalUuid = Guid.NewGuid().ToString(),
        TenantId = Guid.NewGuid(),
    };

    private TimeEntry MakeEntry(Guid userId, Guid taskId, bool running = true) => new()
    {
        Id = Guid.NewGuid(), UserId = userId, TaskItemId = taskId,
        StartedAt = DateTime.UtcNow.AddMinutes(-10),
        EndedAt = running ? null : DateTime.UtcNow,
        DurationSeconds = running ? 0 : 600,
    };

    // ─── 1: Start happy path ───────────────────────────────────────────────

    [Fact]
    public async Task StartAsync_ValidTask_CreatesEntry()
    {
        var task = MakeTask();
        var userId = Guid.NewGuid();

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(userId, task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);
        _timeEntryRepo.Setup(r => r.GetRunningByUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((TimeEntry?)null);

        var result = await _sut.StartAsync(userId, new StartTimeEntryDto(task.Id));

        result.IsRunning.Should().BeTrue();
        _timeEntryGenericRepo.Verify(r => r.AddAsync(It.IsAny<TimeEntry>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── 2: Start auto-stops existing timer ───────────────────────────────

    [Fact]
    public async Task StartAsync_WithExistingTimer_AutoStopsOldAndCreatesNew()
    {
        var task = MakeTask();
        var userId = Guid.NewGuid();
        var existing = MakeEntry(userId, Guid.NewGuid(), running: true);

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(userId, task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);
        _timeEntryRepo.Setup(r => r.GetRunningByUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        await _sut.StartAsync(userId, new StartTimeEntryDto(task.Id));

        // Eski entry durduruldu
        existing.EndedAt.Should().NotBeNull();
        existing.DurationSeconds.Should().BeGreaterThan(0);
        // Eski update + yeni add
        _timeEntryGenericRepo.Verify(r => r.Update(It.IsAny<TimeEntry>()), Times.Once);
        _timeEntryGenericRepo.Verify(r => r.AddAsync(It.IsAny<TimeEntry>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── 3: Stop happy path ────────────────────────────────────────────────

    [Fact]
    public async Task StopAsync_RunningEntry_SetsEndedAtAndDuration()
    {
        var userId = Guid.NewGuid();
        var entry = MakeEntry(userId, Guid.NewGuid(), running: true);
        entry.StartedAt = DateTime.UtcNow.AddMinutes(-5);

        _timeEntryRepo.Setup(r => r.GetByIdAsync(entry.Id, It.IsAny<CancellationToken>())).ReturnsAsync(entry);

        var result = await _sut.StopAsync(userId, entry.Id);

        result.IsRunning.Should().BeFalse();
        result.DurationSeconds.Should().BeGreaterThan(0);
    }

    // ─── 4: Stop already stopped → 422 ────────────────────────────────────

    [Fact]
    public async Task StopAsync_AlreadyStopped_ThrowsBusinessRuleException()
    {
        var userId = Guid.NewGuid();
        var entry = MakeEntry(userId, Guid.NewGuid(), running: false); // Zaten durmuş

        _timeEntryRepo.Setup(r => r.GetByIdAsync(entry.Id, It.IsAny<CancellationToken>())).ReturnsAsync(entry);

        var act = async () => await _sut.StopAsync(userId, entry.Id);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "ENTRY_ALREADY_STOPPED");
    }

    // ─── 5: GetRunning returns null when no timer ──────────────────────────

    [Fact]
    public async Task GetRunningAsync_NoActiveTimer_ReturnsNull()
    {
        _timeEntryRepo.Setup(r => r.GetRunningByUserAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TimeEntry?)null);

        var result = await _sut.GetRunningAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    // ─── 6: Duration calculation ───────────────────────────────────────────

    [Fact]
    public async Task StopAsync_CalculatesDurationCorrectly()
    {
        var userId = Guid.NewGuid();
        var start = DateTime.UtcNow.AddSeconds(-300); // 5 dakika önce
        var entry = new TimeEntry
        {
            Id = Guid.NewGuid(), UserId = userId, TaskItemId = Guid.NewGuid(),
            StartedAt = start, EndedAt = null, DurationSeconds = 0,
        };

        _timeEntryRepo.Setup(r => r.GetByIdAsync(entry.Id, It.IsAny<CancellationToken>())).ReturnsAsync(entry);

        var result = await _sut.StopAsync(userId, entry.Id);

        result.DurationSeconds.Should().BeGreaterThanOrEqualTo(299);
        result.DurationSeconds.Should().BeLessThanOrEqualTo(310); // küçük zaman farkı toleransı
    }

    // ─── 7: Stop as different user → 403 ──────────────────────────────────

    [Fact]
    public async Task StopAsync_DifferentUser_ThrowsForbiddenException()
    {
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var entry = MakeEntry(ownerId, Guid.NewGuid(), running: true);

        _timeEntryRepo.Setup(r => r.GetByIdAsync(entry.Id, It.IsAny<CancellationToken>())).ReturnsAsync(entry);

        var act = async () => await _sut.StopAsync(otherId, entry.Id);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // ─── 8: Delete own entry ──────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_OwnEntry_Removes()
    {
        var userId = Guid.NewGuid();
        var entry = MakeEntry(userId, Guid.NewGuid(), running: false);

        _timeEntryRepo.Setup(r => r.GetByIdAsync(entry.Id, It.IsAny<CancellationToken>())).ReturnsAsync(entry);

        await _sut.DeleteAsync(userId, entry.Id);

        _timeEntryGenericRepo.Verify(r => r.Remove(It.IsAny<TimeEntry>()), Times.Once);
    }
}
