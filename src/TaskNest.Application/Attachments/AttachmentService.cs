using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using TaskNest.Application.Authorization;
using TaskNest.Application.DTOs.Attachment;
using TaskNest.Application.RealTime;
using TaskNest.Application.Storage;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Application.Attachments;

public class AttachmentService : IAttachmentService
{
    private static readonly string[] AllowedContentTypes =
    {
        "image/jpeg", "image/png", "image/gif", "image/webp",
        "application/pdf",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "text/plain",
        "application/zip",
    };

    private static readonly string[] AllowedExtensions =
        { ".jpg", ".jpeg", ".png", ".gif", ".webp", ".pdf", ".docx", ".xlsx", ".txt", ".zip" };

    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IBlobStorageService _blobService;
    private readonly IBoardEventBroadcaster _broadcaster;
    private readonly string _containerName;
    private readonly long _maxSizeBytes;
    private readonly TimeSpan _sasExpiry;

    public AttachmentService(
        IUnitOfWork uow,
        IWorkspaceAuthorizationService auth,
        IBlobStorageService blobService,
        IBoardEventBroadcaster broadcaster,
        IConfiguration config)
    {
        _uow = uow;
        _auth = auth;
        _blobService = blobService;
        _broadcaster = broadcaster;
        _containerName = config["AzureStorage:ContainerName"] ?? "attachments";
        _maxSizeBytes = config.GetValue<long>("App:MaxAttachmentSizeBytes", 26_214_400); // 25 MB
        _sasExpiry = TimeSpan.FromHours(config.GetValue<double>("App:SasExpiryHours", 1));
    }

    public async Task<AttachmentUploadResponseDto> UploadAsync(
        Guid userId, Guid taskItemId, IFormFile file, CancellationToken ct = default)
    {
        var task = await _uow.Repository<TaskItemEntity>().GetByIdAsync(taskItemId, ct)
            ?? throw new EntityNotFoundException("Task", taskItemId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        // File validation
        if (file.Length > _maxSizeBytes)
            throw new BusinessRuleException("FILE_TOO_LARGE",
                $"Dosya boyutu {_maxSizeBytes / 1_048_576} MB sınırını aşıyor.");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext) || !AllowedContentTypes.Contains(file.ContentType))
            throw new BusinessRuleException("INVALID_FILE_TYPE",
                $"Desteklenmeyen dosya türü: {file.ContentType}");

        // Blob path: {tenantId}/{taskId}/{guid}-{safeFileName}
        var safeFileName = Path.GetFileName(file.FileName);
        var blobPath = $"{task.TenantId}/{taskItemId}/{Guid.NewGuid()}-{safeFileName}";

        await using var stream = file.OpenReadStream();
        await _blobService.UploadAsync(_containerName, blobPath, stream, file.ContentType, ct);

        var attachment = new Attachment
        {
            TaskItemId = taskItemId,
            UploadedByUserId = userId,
            FileName = safeFileName,
            ContentType = file.ContentType,
            SizeBytes = file.Length,
            BlobPath = blobPath,
        };
        await _uow.Repository<Attachment>().AddAsync(attachment, ct);
        await _uow.SaveChangesAsync(ct);

        var downloadUrl = await _blobService.GenerateSasUrlAsync(
            _containerName, blobPath, _sasExpiry, ct);

        // Phase 3.9: broadcast TaskUpdated (attachment count değişti)
        var list = await _uow.Lists.GetByIdAsync(task.ListId, ct);
        if (list is not null)
            await _broadcaster.BroadcastTaskUpdatedAsync(list.BoardId,
                new DTOs.Task.TaskDto(task.Id, task.Title, task.Description,
                    task.Priority.ToString(), task.DueDate, task.IsCompleted, task.CompletedAt,
                    task.Position, task.ListId, task.ProjectId, task.ExternalUuid,
                    task.AssigneeUserId, null, null, task.EstimatedMinutes,
                    Array.Empty<DTOs.Label.LabelDto>(),
                    Array.Empty<DTOs.Task.AssigneeDto>(),
                    task.CreatedAt), ct);

        // TODO Phase 3.11 (DUR 11): log activity

        return new AttachmentUploadResponseDto(
            attachment.Id, taskItemId, safeFileName,
            file.ContentType, file.Length, downloadUrl,
            DateTime.UtcNow.Add(_sasExpiry), attachment.CreatedAt);
    }

    public async Task<string> GetDownloadUrlAsync(
        Guid userId, Guid attachmentId, CancellationToken ct = default)
    {
        var attachment = await _uow.Attachments.GetByIdAsync(attachmentId, ct)
            ?? throw new EntityNotFoundException("Attachment", attachmentId);

        var task = await _uow.Repository<TaskItemEntity>().GetByIdAsync(attachment.TaskItemId, ct)
            ?? throw new EntityNotFoundException("Task", attachment.TaskItemId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        return await _blobService.GenerateSasUrlAsync(_containerName, attachment.BlobPath, _sasExpiry, ct);
    }

    public async Task DeleteAsync(Guid userId, Guid attachmentId, CancellationToken ct = default)
    {
        var attachment = await _uow.Attachments.GetByIdAsync(attachmentId, ct)
            ?? throw new EntityNotFoundException("Attachment", attachmentId);

        // Yükleyen veya proje Admin silebilir
        if (attachment.UploadedByUserId != userId)
        {
            var task = await _uow.Repository<TaskItemEntity>().GetByIdAsync(attachment.TaskItemId, ct)
                ?? throw new EntityNotFoundException("Task", attachment.TaskItemId);
            await _auth.EnsureCanManageProjectAsync(userId, task.ProjectId, ct);
        }

        // Metadata soft-delete; blob 30 gün retain edilir (Phase 4'te Hangfire cleanup)
        _uow.Repository<Attachment>().Remove(attachment);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3.11 (DUR 11): log activity
    }
}
