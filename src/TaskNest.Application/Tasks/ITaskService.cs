using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Task;

namespace TaskNest.Application.Tasks;

public interface ITaskService
{
    Task<TaskDetailDto> GetByIdAsync(Guid userId, Guid taskId, CancellationToken ct = default);
    Task<TaskDto> CreateAsync(Guid userId, CreateTaskDto dto, CancellationToken ct = default);
    Task<TaskDto> UpdateAsync(Guid userId, Guid taskId, UpdateTaskDto dto, CancellationToken ct = default);

    /// <summary>
    /// Görevi farklı liste veya pozisyona taşır.
    /// targetListId task'ın mevcut board'una ait olmalı.
    /// PositionCalculator ile yeni position hesaplanır.
    /// </summary>
    Task<TaskDto> MoveAsync(Guid userId, Guid taskId, MoveTaskDto dto, CancellationToken ct = default);

    Task<TaskDto> AssignAsync(Guid userId, Guid taskId, AssignTaskDto dto, CancellationToken ct = default);
    Task<TaskDto> UpdateAssigneesAsync(Guid userId, Guid taskId, UpdateAssigneesDto dto, CancellationToken ct = default);
    Task<TaskDto> CompleteAsync(Guid userId, Guid taskId, CompleteTaskDto dto, CancellationToken ct = default);
    Task<TaskDto> UpdateLabelsAsync(Guid userId, Guid taskId, UpdateTaskLabelsDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid userId, Guid taskId, CancellationToken ct = default);

    Task<PagedResultDto<TaskDto>> GetMyTasksAsync(
        Guid userId, string status, int page, int pageSize, CancellationToken ct = default);

    Task<PagedResultDto<TaskDto>> SearchAsync(
        Guid userId,
        string? query, Guid? projectId, Guid? assigneeUserId, string? priority,
        Guid? labelId, DateTime? dueBefore, DateTime? dueAfter,
        int page, int pageSize,
        CancellationToken ct = default);
}
