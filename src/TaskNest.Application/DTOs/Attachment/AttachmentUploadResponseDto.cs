namespace TaskNest.Application.DTOs.Attachment;

/// <summary>Upload sonrası dönen DTO — download URL dahil.</summary>
public record AttachmentUploadResponseDto(
    Guid Id,
    Guid TaskItemId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string DownloadUrl,
    DateTime DownloadUrlExpiresAt,
    DateTime CreatedAt);
