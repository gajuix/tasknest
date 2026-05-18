using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Moq;
using TaskNest.Application.Attachments;
using TaskNest.Application.Authorization;
using TaskNest.Application.RealTime;
using TaskNest.Application.Storage;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskNest.Tests.Helpers;
using AttachmentEntity = TaskNest.Core.Entities.Attachment;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;
using ListEntity = TaskNest.Core.Entities.List;

namespace TaskNest.Tests.Attachments;

public class AttachmentServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly Mock<IBlobStorageService> _blob;
    private readonly Mock<IBoardEventBroadcaster> _broadcaster;
    private readonly AttachmentService _sut;

    private readonly Mock<IGenericRepository<TaskItemEntity>> _taskRepo;
    private readonly Mock<IAttachmentRepository> _attachRepo;
    private readonly Mock<IGenericRepository<AttachmentEntity>> _attachGenericRepo;
    private readonly Mock<IListRepository> _listRepo;

    public AttachmentServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _auth = new Mock<IWorkspaceAuthorizationService>();
        _blob = new Mock<IBlobStorageService>();
        _broadcaster = new Mock<IBoardEventBroadcaster>();

        _taskRepo = new Mock<IGenericRepository<TaskItemEntity>>();
        _attachRepo = new Mock<IAttachmentRepository>();
        _attachGenericRepo = new Mock<IGenericRepository<AttachmentEntity>>();
        _listRepo = new Mock<IListRepository>();

        _uow.Setup(u => u.Repository<TaskItemEntity>()).Returns(_taskRepo.Object);
        _uow.Setup(u => u.Attachments).Returns(_attachRepo.Object);
        _uow.Setup(u => u.Repository<AttachmentEntity>()).Returns(_attachGenericRepo.Object);
        _uow.Setup(u => u.Lists).Returns(_listRepo.Object);

        _attachGenericRepo.Setup(r => r.AddAsync(It.IsAny<AttachmentEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AttachmentEntity e, CancellationToken _) => e);
        _blob.Setup(b => b.UploadAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://blob/test.pdf");
        _blob.Setup(b => b.GenerateSasUrlAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("https://blob/test.pdf?sas=xxx");
        _broadcaster.Setup(b => b.BroadcastTaskUpdatedAsync(It.IsAny<Guid>(), It.IsAny<TaskNest.Application.DTOs.Task.TaskDto>(), It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);
        _listRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListEntity?)null);

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AzureStorage:ContainerName"] = "attachments",
                ["App:MaxAttachmentSizeBytes"] = "26214400",
                ["App:SasExpiryHours"] = "1",
            })
            .Build();

        _sut = new AttachmentService(_uow.Object, _auth.Object, _blob.Object, _broadcaster.Object, config);
    }

    private TaskItemEntity MakeTask() => new()
    {
        Id = Guid.NewGuid(), ProjectId = Guid.NewGuid(), TenantId = Guid.NewGuid(),
        Title = "T", Position = 100m, ListId = Guid.NewGuid(), CreatedByUserId = Guid.NewGuid(),
        Subtasks = new List<Subtask>(), TaskLabels = new List<TaskLabel>(),
        TimeEntries = new List<TimeEntry>(), Comments = new List<Comment>(),
        Attachments = new List<AttachmentEntity>(), ExternalUuid = Guid.NewGuid().ToString(),
    };

    private IFormFile MakeFormFile(string name = "test.pdf", string contentType = "application/pdf", long size = 1000)
    {
        var mock = new Mock<IFormFile>();
        mock.Setup(f => f.FileName).Returns(name);
        mock.Setup(f => f.ContentType).Returns(contentType);
        mock.Setup(f => f.Length).Returns(size);
        mock.Setup(f => f.OpenReadStream()).Returns(new MemoryStream(new byte[size]));
        return mock.Object;
    }

    // ─── 1: Upload happy path ──────────────────────────────────────────────

    [Fact]
    public async Task UploadAsync_ValidFile_ReturnsDto()
    {
        var task = MakeTask();
        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        var result = await _sut.UploadAsync(Guid.NewGuid(), task.Id, MakeFormFile());

        result.FileName.Should().Be("test.pdf");
        result.ContentType.Should().Be("application/pdf");
        result.DownloadUrl.Should().Contain("sas");
    }

    // ─── 2: File too large → BusinessRuleException ────────────────────────

    [Fact]
    public async Task UploadAsync_FileTooLarge_ThrowsBusinessRuleException()
    {
        var task = MakeTask();
        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        var bigFile = MakeFormFile(size: 26_214_401); // 25 MB + 1

        var act = async () => await _sut.UploadAsync(Guid.NewGuid(), task.Id, bigFile);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "FILE_TOO_LARGE");
    }

    // ─── 3: Invalid file type → BusinessRuleException ────────────────────

    [Fact]
    public async Task UploadAsync_InvalidFileType_ThrowsBusinessRuleException()
    {
        var task = MakeTask();
        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        var exe = MakeFormFile("malware.exe", "application/x-msdownload");

        var act = async () => await _sut.UploadAsync(Guid.NewGuid(), task.Id, exe);

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(e => e.ErrorCode == "INVALID_FILE_TYPE");
    }

    // ─── 4: Task not found → EntityNotFoundException ──────────────────────

    [Fact]
    public async Task UploadAsync_TaskNotFound_ThrowsEntityNotFoundException()
    {
        _taskRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskItemEntity?)null);

        var act = async () => await _sut.UploadAsync(Guid.NewGuid(), Guid.NewGuid(), MakeFormFile());

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    // ─── 5: Delete as uploader ────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_AsUploader_Removes()
    {
        var userId = Guid.NewGuid();
        var attachment = new AttachmentEntity
        {
            Id = Guid.NewGuid(), TaskItemId = Guid.NewGuid(),
            UploadedByUserId = userId, FileName = "f.pdf",
            ContentType = "application/pdf", BlobPath = "path/f.pdf", SizeBytes = 100,
        };

        _attachRepo.Setup(r => r.GetByIdAsync(attachment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(attachment);

        await _sut.DeleteAsync(userId, attachment.Id);

        _attachGenericRepo.Verify(r => r.Remove(It.IsAny<AttachmentEntity>()), Times.Once);
    }

    // ─── 6: Cross-tenant → 404 ────────────────────────────────────────────

    [Fact]
    public async Task UploadAsync_CrossTenantTask_ThrowsEntityNotFoundException()
    {
        // Global filter null task döndürür (cross-tenant)
        _taskRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((TaskItemEntity?)null);

        var act = async () => await _sut.UploadAsync(Guid.NewGuid(), Guid.NewGuid(), MakeFormFile());

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }
}
