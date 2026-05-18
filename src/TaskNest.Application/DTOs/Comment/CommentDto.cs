namespace TaskNest.Application.DTOs.Comment;

public record CommentDto(
    Guid Id,
    Guid TaskItemId,
    Guid AuthorUserId,
    string AuthorName,
    string AuthorAvatarUrl,
    string Body,
    bool IsEdited,
    Guid? ReplyToCommentId,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
