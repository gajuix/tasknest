using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface ICommentRepository : IGenericRepository<Comment>
{
    /// <summary>Görevdeki yorumları yazar bilgisiyle birlikte sayfalanmış döner (CreatedAt ASC).</summary>
    Task<(IReadOnlyList<Comment> Comments, int TotalCount)> GetByTaskPagedAsync(
        Guid taskId, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Yorumu yazar bilgisiyle yükler (güncelleme/silme yetki kontrolü için).</summary>
    Task<Comment?> GetByIdWithAuthorAsync(Guid commentId, CancellationToken ct = default);
}
