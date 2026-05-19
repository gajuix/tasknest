using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface IAttachmentRepository : IGenericRepository<Attachment>
{
    Task<IReadOnlyList<Attachment>> GetByTaskAsync(Guid taskId, CancellationToken ct = default);
    /// <summary>Global query filter'ı atlayarak soft-delete edilmiş, belirli tarihten önce silinen attachment'ları döner.</summary>
    Task<IReadOnlyList<Attachment>> GetExpiredSoftDeletedAsync(DateTime cutoff, CancellationToken ct = default);
}
