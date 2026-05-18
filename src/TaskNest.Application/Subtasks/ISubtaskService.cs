using TaskNest.Application.DTOs.Subtask;

namespace TaskNest.Application.Subtasks;

public interface ISubtaskService
{
    Task<SubtaskDto> CreateAsync(Guid userId, CreateSubtaskDto dto, CancellationToken ct = default);
    Task<SubtaskDto> UpdateAsync(Guid userId, Guid subtaskId, UpdateSubtaskDto dto, CancellationToken ct = default);
    Task<SubtaskDto> CompleteAsync(Guid userId, Guid subtaskId, CompleteSubtaskDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, Guid subtaskId, CancellationToken ct = default);
    Task<SubtaskDto> UpdatePositionAsync(Guid userId, Guid subtaskId, SubtaskPositionDto dto, CancellationToken ct = default);
}
