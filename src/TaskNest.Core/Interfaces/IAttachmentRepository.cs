using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface IAttachmentRepository : IGenericRepository<Attachment>
{
    Task<IReadOnlyList<Attachment>> GetByTaskAsync(Guid taskId, CancellationToken ct = default);
}
