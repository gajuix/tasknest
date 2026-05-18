using Microsoft.AspNetCore.Http;
using TaskNest.Application.DTOs.Attachment;

namespace TaskNest.Application.Attachments;

public interface IAttachmentService
{
    Task<AttachmentUploadResponseDto> UploadAsync(
        Guid userId, Guid taskItemId, IFormFile file, CancellationToken ct = default);

    Task<string> GetDownloadUrlAsync(Guid userId, Guid attachmentId, CancellationToken ct = default);

    Task DeleteAsync(Guid userId, Guid attachmentId, CancellationToken ct = default);
}
