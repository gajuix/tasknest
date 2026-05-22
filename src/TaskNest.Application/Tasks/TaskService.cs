using AutoMapper;
using TaskNest.Application.Activity;
using TaskNest.Application.Authorization;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Task;
using TaskNest.Application.RealTime;
using TaskNest.Application.RealTime.Events;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using ListEntity = TaskNest.Core.Entities.List;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;
using TaskAssigneeEntity = TaskNest.Core.Entities.TaskAssignee;
using TaskLabelEntity = TaskNest.Core.Entities.TaskLabel;
using UserEntity = TaskNest.Core.Entities.User;

namespace TaskNest.Application.Tasks;

public class TaskService : ITaskService
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IMapper _mapper;
    private readonly IBoardEventBroadcaster _broadcaster;
    private readonly IActivityLogger _activityLogger;

    public TaskService(
        IUnitOfWork uow,
        IWorkspaceAuthorizationService auth,
        IMapper mapper,
        IBoardEventBroadcaster broadcaster,
        IActivityLogger activityLogger)
    {
        _uow = uow;
        _auth = auth;
        _mapper = mapper;
        _broadcaster = broadcaster;
        _activityLogger = activityLogger;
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

        await _activityLogger.LogAsync(userId, ActivityAction.Created, "Task", task.Id,
            board.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var saved = await _uow.Tasks.GetByIdWithDetailsAsync(task.Id, ct) ?? task;
        var taskDto = _mapper.Map<TaskDto>(saved);

        // Phase 3.9: broadcast TaskCreated
        await _broadcaster.BroadcastTaskCreatedAsync(board.Id, taskDto, ct);

        return taskDto;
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
        await _activityLogger.LogAsync(userId, ActivityAction.Updated, "Task", task.Id,
            task.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var saved = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct) ?? task;
        var taskDto = _mapper.Map<TaskDto>(saved);

        // Phase 3.9: broadcast TaskUpdated
        var boardId = await GetBoardIdForTaskAsync(task, ct);
        if (boardId != Guid.Empty)
            await _broadcaster.BroadcastTaskUpdatedAsync(boardId, taskDto, ct);

        return taskDto;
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

        var fromListId = task.ListId;
        task.ListId = dto.TargetListId;
        task.Position = newPosition;
        _uow.Repository<TaskItemEntity>().Update(task);
        await _activityLogger.LogAsync(userId, ActivityAction.Moved, "Task", task.Id,
            task.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var saved = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct) ?? task;
        var taskDto = _mapper.Map<TaskDto>(saved);

        // Phase 3.9: broadcast TaskMoved
        var moveBoardId = targetList.BoardId;
        var callerUser = await _uow.Repository<UserEntity>().FirstOrDefaultAsync(u => u.Id == userId, ct);
        var movedBy = callerUser != null ? $"{callerUser.FirstName} {callerUser.LastName}" : string.Empty;
        var moveEvent = new TaskMovedEvent(taskId, fromListId, dto.TargetListId, newPosition, userId, movedBy);
        await _broadcaster.BroadcastTaskMovedAsync(moveBoardId, moveEvent, ct);

        return taskDto;
    }

    public async Task<TaskDto> AssignAsync(
        Guid userId, Guid taskId, AssignTaskDto dto, CancellationToken ct = default)
    {
        var task = await _uow.Tasks.GetByIdAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        // Backward compat: primary assignee güncellenir
        task.AssigneeUserId = dto.AssigneeUserId;
        _uow.Repository<TaskItemEntity>().Update(task);

        // TaskAssignees tablosunu senkronize et (tek kişilik atama)
        var assigneeRepo = _uow.Repository<TaskAssigneeEntity>();
        if (assigneeRepo != null)
        {
            var existingAssignees = await assigneeRepo.FindAsync(ta => ta.TaskItemId == taskId, ct);
            foreach (var a in existingAssignees ?? []) assigneeRepo.Remove(a);

            if (dto.AssigneeUserId.HasValue)
            {
                await assigneeRepo.AddAsync(new TaskAssigneeEntity
                {
                    TaskItemId = taskId,
                    UserId = dto.AssigneeUserId.Value,
                    AssignedByUserId = userId,
                }, ct);
            }
        }

        var assignAction = dto.AssigneeUserId.HasValue ? ActivityAction.Assigned : ActivityAction.Unassigned;
        await _activityLogger.LogAsync(userId, assignAction, "Task", task.Id, task.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var savedAssign = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct) ?? task;
        var assignDto = _mapper.Map<TaskDto>(savedAssign);

        var assignBoardId = await GetBoardIdForTaskAsync(task, ct);
        if (assignBoardId != Guid.Empty)
            await _broadcaster.BroadcastTaskUpdatedAsync(assignBoardId, assignDto, ct);

        return assignDto;
    }

    /// <summary>Bir görevin atananlarını tamamen değiştirir. İlk atanan primary assignee olur.</summary>
    public async Task<TaskDto> UpdateAssigneesAsync(
        Guid userId, Guid taskId, UpdateAssigneesDto dto, CancellationToken ct = default)
    {
        var task = await _uow.Tasks.GetByIdAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        // Mevcut tüm atananları kaldır
        var existing = await _uow.Repository<TaskAssigneeEntity>()
            .FindAsync(ta => ta.TaskItemId == taskId, ct);
        foreach (var a in existing ?? []) _uow.Repository<TaskAssigneeEntity>().Remove(a);

        // Yeni atananları ekle
        foreach (var assigneeId in dto.AssigneeUserIds.Distinct())
        {
            await _uow.Repository<TaskAssigneeEntity>().AddAsync(
                new TaskAssigneeEntity { TaskItemId = taskId, UserId = assigneeId, AssignedByUserId = userId }, ct);
        }

        // Primary assignee (backward compat): ilk seçilen veya null
        task.AssigneeUserId = dto.AssigneeUserIds.FirstOrDefault() == Guid.Empty
            ? null
            : (Guid?)dto.AssigneeUserIds.FirstOrDefault();
        _uow.Repository<TaskItemEntity>().Update(task);

        await _activityLogger.LogAsync(userId, ActivityAction.Assigned, "Task", task.Id, task.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var saved = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct) ?? task;
        var taskDto = _mapper.Map<TaskDto>(saved);

        var boardId = await GetBoardIdForTaskAsync(task, ct);
        if (boardId != Guid.Empty) await _broadcaster.BroadcastTaskUpdatedAsync(boardId, taskDto, ct);

        return taskDto;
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
        var completeAction = dto.IsCompleted ? ActivityAction.Completed : ActivityAction.Reopened;
        await _activityLogger.LogAsync(userId, completeAction, "Task", task.Id,
            task.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var savedComplete = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct) ?? task;
        var completeDto = _mapper.Map<TaskDto>(savedComplete);

        // Phase 3.9: broadcast TaskUpdated (tamamlanma durumu)
        var completeBoardId = await GetBoardIdForTaskAsync(task, ct);
        if (completeBoardId != Guid.Empty)
            await _broadcaster.BroadcastTaskUpdatedAsync(completeBoardId, completeDto, ct);

        return completeDto;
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

        await _activityLogger.LogAsync(userId, ActivityAction.LabelAdded, "Task", task.Id,
            task.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var savedLabels = await _uow.Tasks.GetByIdWithDetailsAsync(taskId, ct) ?? task;
        var labelsDto = _mapper.Map<TaskDto>(savedLabels);

        // Phase 3.9: broadcast TaskUpdated (etiket değişikliği)
        var labelsBoardId = await GetBoardIdForTaskAsync(task, ct);
        if (labelsBoardId != Guid.Empty)
            await _broadcaster.BroadcastTaskUpdatedAsync(labelsBoardId, labelsDto, ct);

        return labelsDto;
    }

    public async Task DeleteAsync(
        Guid userId, Guid taskId, CancellationToken ct = default)
    {
        var task = await _uow.Tasks.GetByIdAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        // Delete için project Admin yetkisi gerekiyor
        await _auth.EnsureCanManageProjectAsync(userId, task.ProjectId, ct);

        // BoardId'yi silmeden önce al
        var deleteBoardId = await GetBoardIdForTaskAsync(task, ct);
        var deleteProjectId = task.ProjectId;

        _uow.Repository<TaskItemEntity>().Remove(task);
        await _activityLogger.LogAsync(userId, ActivityAction.Deleted, "Task", taskId,
            deleteProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        // Phase 3.9: broadcast TaskDeleted
        if (deleteBoardId != Guid.Empty)
            await _broadcaster.BroadcastTaskDeletedAsync(deleteBoardId, taskId, ct);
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

    /// <summary>Task'ın ListId'sinden BoardId'yi bulur (broadcast için).</summary>
    private async Task<Guid> GetBoardIdForTaskAsync(TaskItemEntity task, CancellationToken ct)
    {
        var list = await _uow.Lists.GetByIdAsync(task.ListId, ct);
        return list?.BoardId ?? Guid.Empty;
    }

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
