using TaskNest.Application.DTOs.Label;

namespace TaskNest.Application.Labels;

public interface ILabelService
{
    Task<IReadOnlyList<LabelDto>> GetByProjectAsync(Guid userId, Guid projectId, CancellationToken ct = default);
    Task<LabelDto> CreateAsync(Guid userId, CreateLabelDto dto, CancellationToken ct = default);
    Task<LabelDto> UpdateAsync(Guid userId, Guid labelId, UpdateLabelDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, Guid labelId, CancellationToken ct = default);
}
