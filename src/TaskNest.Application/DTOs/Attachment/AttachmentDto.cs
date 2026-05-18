namespace TaskNest.Application.DTOs.Attachment;

public record AttachmentDto(
    Guid Id,
    Guid TaskItemId,
    string FileName,
    string ContentType,
    long SizeBytes,
    Guid UploadedByUserId,
    string? Thumbnail,
    DateTime CreatedAt);
