using AutoMapper;
using TaskNest.Application.Authorization;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Task;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using ListEntity = TaskNest.Core.Entities.List;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;
using TaskLabelEntity = TaskNest.Core.Entities.TaskLabel;

namespace TaskNest.Application.Tasks;

public class TaskService : ITaskService
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IMapper _mapper;

    public TaskService(IUnitOfWork uow, IWorkspaceAuthorizationService auth, IMapper mapper)
    {
        _uow = uow;
        _auth = auth;
        _mapper = mapper;
    }

    public async Task<TaskDetailDto> GetByIdAsync(
        Guid userId, Guid taskId, CancellationToken ct = default)
    {
        var task = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        return _mapper.Map<TaskDetailDto>(task);
    }

    public async Task<TaskDto> CreateAsync(
        Guid userId, CreateTaskDto dto, CancellationToken ct = default)
    {
        var list = await _uow.Lists.GetByIdAsync(dto.ListId, ct)
            ?? throw new EntityNotFoundException("List", dto.ListId);

        // List'in board'undan proje bul
        var board = await _uow.Boards.GetByIdAsync(list.BoardId, ct)
            ?? throw new EntityNotFoundException("Board", list.BoardId);

        await _auth.EnsureCanAccessProjectAsync(userId, board.ProjectId, ct);

        // Etiket doğrulaması
        var labelIds = dto.LabelIds ?? new List<Guid>();
        await ValidateLabelsAsync(labelIds, board.ProjectId, ct);

        // Position hesapla
        var maxPos = await _uow.Tasks.GetMaxPositionInListAsync(dto.ListId, ct);
        var position = PositionCalculator.Calculate(maxPos, null);

        if (!Enum.TryParse<TaskPriority>(dto.Priority, out var priority))
            priority = TaskPriority.Normal;

        var task = new TaskItemEntity
        {
            ListId = dto.ListId,
            ProjectId = board.ProjectId,
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim(),
            Position = position,
            Priority = priority,
            DueDate = dto.DueDate,
            AssigneeUserId = dto.AssigneeUserId,
            CreatedByUserId = userId,
            EstimatedMinutes = dto.EstimatedMinutes,
            ExternalUuid = Guid.NewGuid().ToString(),
        };
        await _uow.Repository<TaskItemEntity>().AddAsync(task, ct);

        // Etiketleri ekle
        foreach (var labelId in labelIds)
        {
            var tl = new TaskLabelEntity { TaskItemId = task.Id, LabelId = labelId };
            await _uow.Repository<TaskLabelEntity>().AddAsync(tl, ct);
        }

        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3.9 (DUR 9): broadcast TaskCreated via BoardHub
        // TODO Phase 3.11 (DUR 11): log activity (Action.Created)

        var saved = await _uow.Tasks.GetByIdWithDetailsAsync(task.Id, ct) ?? task;
        return _mapper.Map<TaskDto>(saved);
    }

    public async Task<TaskDto> UpdateAsync(
        Guid userId, Guid taskId, UpdateTaskDto dto, CancellationToken ct = default)
    {
        var task = await _uow.Tasks.GetByIdAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        if (!Enum.TryParse<TaskPriority>(dto.Priority, out var priority))
            throw new Core.Exceptions.ValidationException(new Dictionary<string, string[]>
            {
                ["priority"] = [$"Geçersiz öncelik: {dto.Priority}"]
            });

        task.Title = dto.Title.Trim();
        task.Description = dto.Description?.Trim();
        task.Priority = priority;
        task.DueDate = dto.DueDate;
        task.EstimatedMinutes = dto.EstimatedMinutes;

        _uow.Repository<TaskItemEntity>().Update(task);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3.9 (DUR 9): broadcast TaskUpdated via BoardHub
        // TODO Phase 3.11 (DUR 11): log activity (Action.Updated)

        var saved = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct) ?? task;
        return _mapper.Map<TaskDto>(saved);
    }

    /// <summary>
    /// Task'ı aynı board içinde başka bir liste veya pozisyona taşır.
    /// Board sınırı dışına çıkmak yasak — farklı board'a taşınmak istenirse 400 fırlatılır.
    /// PositionCalculator ile neighbor positions üzerinden hesaplama yapılır.
    /// </summary>
    public async Task<TaskDto> MoveAsync(
        Guid userId, Guid taskId, MoveTaskDto dto, CancellationToken ct = default)
    {
        var task = await _uow.Tasks.GetByIdAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        // Her iki liste de aynı board'a mı ait?
        var currentList = await _uow.Lists.GetByIdAsync(task.ListId, ct)
            ?? throw new EntityNotFoundException("List", task.ListId);
        var targetList = await _uow.Lists.GetByIdAsync(dto.TargetListId, ct)
            ?? throw new EntityNotFoundException("List", dto.TargetListId);

        if (currentList.BoardId != targetList.BoardId)
            throw new BusinessRuleException("INVALID_MOVE",
                "Task yalnızca aynı board içindeki listeler arasında taşınabilir.");

        // Position hesapla
        decimal newPosition;

        if (dto.AfterTaskId.HasValue)
        {
            // AfterTaskId'den sonra → o task + bir sonraki arasına koy
            var (afterPos, nextPos) = await _uow.Tasks
                .GetNeighborPositionsAfterAsync(dto.TargetListId, dto.AfterTaskId.Value, taskId, ct);
            newPosition = PositionCalculator.Calculate(afterPos, nextPos);
        }
        else if (dto.BeforeTaskId.HasValue)
        {
            // BeforeTaskId'den önce → bir önceki + o task arasına koy
            var (prevPos, beforePos) = await _uow.Tasks
                .GetNeighborPositionsBeforeAsync(dto.TargetListId, dto.BeforeTaskId.Value, taskId, ct);
            newPosition = PositionCalculator.Calculate(prevPos, beforePos);
        }
        else
        {
            // Listenin sonuna ekle
            var maxPos = await _uow.Tasks.GetMaxPositionInListAsync(dto.TargetListId, ct);
            newPosition = PositionCalculator.Calculate(maxPos, null);
        }

        // Gap küçükse rebalance gerekebilir — Phase 3 Hangfire job
        if (task.ListId == dto.TargetListId &&
            Math.Abs(newPosition - task.Position) < 0.001m)
        {
            // TODO Phase 3: trigger Hangfire rebalance job
        }

        task.ListId = dto.TargetListId;
        task.Position = newPosition;
        _uow.Repository<TaskItemEntity>().Update(task);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3.9 (DUR 9): broadcast TaskMoved via BoardHub
        // TODO Phase 3.11 (DUR 11): log activity (Action.Moved)

        var saved = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct) ?? task;
        return _mapper.Map<TaskDto>(saved);
    }

    public async Task<TaskDto> AssignAsync(
        Guid userId, Guid taskId, AssignTaskDto dto, CancellationToken ct = default)
    {
        var task = await _uow.Tasks.GetByIdAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        task.AssigneeUserId = dto.AssigneeUserId;
        _uow.Repository<TaskItemEntity>().Update(task);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3.9 (DUR 9): broadcast TaskUpdated via BoardHub
        // TODO Phase 3.11 (DUR 11): log activity (Action.Assigned / Action.Unassigned)

        var saved = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct) ?? task;
        return _mapper.Map<TaskDto>(saved);
    }

    public async Task<TaskDto> CompleteAsync(
        Guid userId, Guid taskId, CompleteTaskDto dto, CancellationToken ct = default)
    {
        var task = await _uow.Tasks.GetByIdAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        task.IsCompleted = dto.IsCompleted;
        task.CompletedAt = dto.IsCompleted ? DateTime.UtcNow : null;
        _uow.Repository<TaskItemEntity>().Update(task);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3.9 (DUR 9): broadcast TaskUpdated via BoardHub
        // TODO Phase 3.11 (DUR 11): log activity (Action.Completed / Action.Reopened)

        var saved = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct) ?? task;
        return _mapper.Map<TaskDto>(saved);
    }

    /// <summary>
    /// Görevin etiketlerini tamamen değiştirir (full replace).
    /// Tüm etiketler aynı projeye ait olmalı — farklı proje etiketi geçersizdir.
    /// </summary>
    public async Task<TaskDto> UpdateLabelsAsync(
        Guid userId, Guid taskId, UpdateTaskLabelsDto dto, CancellationToken ct = default)
    {
        var task = await _uow.Tasks.GetByIdAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        await ValidateLabelsAsync(dto.LabelIds, task.ProjectId, ct);

        // Mevcut etiket bağlantılarını soft-delete ile kaldır
        var existing = await _uow.Repository<TaskLabelEntity>()
            .FindAsync(tl => tl.TaskItemId == taskId, ct);

        foreach (var tl in existing)
            _uow.Repository<TaskLabelEntity>().Remove(tl);

        // Yeni etiket bağlantıları
        foreach (var labelId in dto.LabelIds)
        {
            var tl = new TaskLabelEntity { TaskItemId = taskId, LabelId = labelId };
            await _uow.Repository<TaskLabelEntity>().AddAsync(tl, ct);
        }

        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3.9 (DUR 9): broadcast TaskUpdated via BoardHub
        // TODO Phase 3.11 (DUR 11): log activity (Action.LabelAdded / LabelRemoved)

        var saved = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct) ?? task;
        return _mapper.Map<TaskDto>(saved);
    }

    public async Task DeleteAsync(
        Guid userId, Guid taskId, CancellationToken ct = default)
    {
        var task = await _uow.Tasks.GetByIdAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        // Delete için project Admin yetkisi gerekiyor
        await _auth.EnsureCanManageProjectAsync(userId, task.ProjectId, ct);

        _uow.Repository<TaskItemEntity>().Remove(task);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3.9 (DUR 9): broadcast TaskDeleted via BoardHub
        // TODO Phase 3.11 (DUR 11): log activity (Action.Deleted)
    }

    public async Task<PagedResultDto<TaskDto>> GetMyTasksAsync(
        Guid userId, string status, int page, int pageSize, CancellationToken ct = default)
    {
        var (tasks, total) = await _uow.Tasks.GetMyTasksPagedAsync(userId, status, page, pageSize, ct);
        var items = _mapper.Map<IReadOnlyList<TaskDto>>(tasks);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        return new PagedResultDto<TaskDto>(items, total, page, pageSize, totalPages);
    }

    public async Task<PagedResultDto<TaskDto>> SearchAsync(
        Guid userId,
        string? query, Guid? projectId, Guid? assigneeUserId, string? priority,
        Guid? labelId, DateTime? dueBefore, DateTime? dueAfter,
        int page, int pageSize,
        CancellationToken ct = default)
    {
        var (tasks, total) = await _uow.Tasks.SearchAsync(
            query, projectId, assigneeUserId, priority,
            labelId, dueBefore, dueAfter, page, pageSize, ct);
        var items = _mapper.Map<IReadOnlyList<TaskDto>>(tasks);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        return new PagedResultDto<TaskDto>(items, total, page, pageSize, totalPages);
    }

    // ─── Yardımcı metodlar ────────────────────────────────────────────────

    private async Task ValidateLabelsAsync(
        IReadOnlyList<Guid> labelIds, Guid projectId, CancellationToken ct)
    {
        if (!labelIds.Any()) return;

        foreach (var labelId in labelIds)
        {
            var label = await _uow.Labels.GetByIdAsync(labelId, ct);
            if (label is null)
                throw new EntityNotFoundException("Label", labelId);
            if (label.ProjectId != projectId)
                throw new BusinessRuleException("INVALID_LABEL",
                    $"Etiket (ID: {labelId}) bu projeye ait değil.");
        }
    }
}
