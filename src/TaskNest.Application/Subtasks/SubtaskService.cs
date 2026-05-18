using AutoMapper;
using TaskNest.Application.Authorization;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Subtask;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Application.Subtasks;

public class SubtaskService : ISubtaskService
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IMapper _mapper;

    public SubtaskService(IUnitOfWork uow, IWorkspaceAuthorizationService auth, IMapper mapper)
    {
        _uow = uow;
        _auth = auth;
        _mapper = mapper;
    }

    public async Task<SubtaskDto> CreateAsync(
        Guid userId, CreateSubtaskDto dto, CancellationToken ct = default)
    {
        var task = await _uow.Repository<TaskItemEntity>().GetByIdAsync(dto.TaskItemId, ct)
            ?? throw new EntityNotFoundException("Task", dto.TaskItemId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        var maxPos = await _uow.Subtasks.GetMaxPositionInTaskAsync(dto.TaskItemId, ct);
        var position = PositionCalculator.Calculate(maxPos, null);

        var subtask = new Subtask
        {
            TaskItemId = dto.TaskItemId,
            Title = dto.Title.Trim(),
            Position = position,
        };
        await _uow.Repository<Subtask>().AddAsync(subtask, ct);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3.9 (DUR 9): broadcast TaskUpdated via BoardHub
        // TODO Phase 3.11 (DUR 11): log activity
        return _mapper.Map<SubtaskDto>(subtask);
    }

    public async Task<SubtaskDto> UpdateAsync(
        Guid userId, Guid subtaskId, UpdateSubtaskDto dto, CancellationToken ct = default)
    {
        var (subtask, task) = await LoadSubtaskWithTaskAsync(subtaskId, ct);
        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        subtask.Title = dto.Title.Trim();
        _uow.Repository<Subtask>().Update(subtask);
        await _uow.SaveChangesAsync(ct);

        return _mapper.Map<SubtaskDto>(subtask);
    }

    public async Task<SubtaskDto> CompleteAsync(
        Guid userId, Guid subtaskId, CompleteSubtaskDto dto, CancellationToken ct = default)
    {
        var (subtask, task) = await LoadSubtaskWithTaskAsync(subtaskId, ct);
        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        subtask.IsCompleted = dto.IsCompleted;
        subtask.CompletedAt = dto.IsCompleted ? DateTime.UtcNow : null;
        _uow.Repository<Subtask>().Update(subtask);
        await _uow.SaveChangesAsync(ct);

        return _mapper.Map<SubtaskDto>(subtask);
    }

    public async Task DeleteAsync(
        Guid userId, Guid subtaskId, CancellationToken ct = default)
    {
        var (subtask, task) = await LoadSubtaskWithTaskAsync(subtaskId, ct);
        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        _uow.Repository<Subtask>().Remove(subtask);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<SubtaskDto> UpdatePositionAsync(
        Guid userId, Guid subtaskId, SubtaskPositionDto dto, CancellationToken ct = default)
    {
        var (subtask, task) = await LoadSubtaskWithTaskAsync(subtaskId, ct);
        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        var all = await _uow.Subtasks.GetByTaskOrderedAsync(subtask.TaskItemId, ct);
        var others = all.Where(s => s.Id != subtaskId).OrderBy(s => s.Position).ToList();

        decimal? before = null;
        decimal? after = null;

        if (dto.AfterSubtaskId.HasValue)
        {
            var afterSub = others.FirstOrDefault(s => s.Id == dto.AfterSubtaskId.Value);
            if (afterSub is not null)
            {
                before = afterSub.Position;
                var idx = others.IndexOf(afterSub);
                after = idx + 1 < others.Count ? others[idx + 1].Position : null;
            }
        }
        else
        {
            after = others.Count > 0 ? others[0].Position : null;
        }

        subtask.Position = PositionCalculator.Calculate(before, after);
        _uow.Repository<Subtask>().Update(subtask);
        await _uow.SaveChangesAsync(ct);

        return _mapper.Map<SubtaskDto>(subtask);
    }

    private async Task<(Subtask Subtask, TaskItemEntity Task)> LoadSubtaskWithTaskAsync(
        Guid subtaskId, CancellationToken ct)
    {
        var subtask = await _uow.Subtasks.GetByIdAsync(subtaskId, ct)
            ?? throw new EntityNotFoundException("Subtask", subtaskId);
        var task = await _uow.Repository<TaskItemEntity>().GetByIdAsync(subtask.TaskItemId, ct)
            ?? throw new EntityNotFoundException("Task", subtask.TaskItemId);
        return (subtask, task);
    }
}
