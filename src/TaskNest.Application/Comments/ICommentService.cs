using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Comment;

namespace TaskNest.Application.Comments;

public interface ICommentService
{
    Task<CommentDto> CreateAsync(Guid userId, CreateCommentDto dto, CancellationToken ct = default);

    Task<PagedResultDto<CommentDto>> GetByTaskAsync(
        Guid userId, Guid taskId, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Yalnızca yorum sahibi düzenleyebilir.</summary>
    Task<CommentDto> UpdateAsync(Guid userId, Guid commentId, UpdateCommentDto dto, CancellationToken ct = default);

    /// <summary>Yorum sahibi VEYA proje Admin'i silebilir.</summary>
    Task DeleteAsync(Guid userId, Guid commentId, CancellationToken ct = default);
}
