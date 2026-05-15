using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

public interface ILabelRepository : IGenericRepository<Label>
{
    Task<IReadOnlyList<Label>> GetByProjectAsync(Guid projectId, CancellationToken ct = default);

    /// <summary>(ProjectId, Name) unique kontrolü için.</summary>
    Task<bool> ExistsByNameAsync(Guid projectId, string name, CancellationToken ct = default);
}
