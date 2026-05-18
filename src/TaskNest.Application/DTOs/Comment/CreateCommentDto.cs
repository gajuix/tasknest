namespace TaskNest.Application.DTOs.Comment;

public record CreateCommentDto(
    Guid TaskItemId,
    string Body,
    Guid? ReplyToCommentId = null);
