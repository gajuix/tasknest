using AutoMapper;
using TaskNest.Application.Authorization;
using TaskNest.Application.DTOs.TimeEntry;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Application.TimeEntries;

public class TimeEntryService : ITimeEntryService
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IMapper _mapper;

    public TimeEntryService(IUnitOfWork uow, IWorkspaceAuthorizationService auth, IMapper mapper)
    {
        _uow = uow;
        _auth = auth;
        _mapper = mapper;
    }

    /// <summary>
    /// Timer başlatır.
    /// Kullanıcının aktif timer'ı varsa otomatik durdurulur.
    /// Her iki işlem tek SaveChanges ile atomik.
    /// </summary>
    public async Task<TimeEntryDto> StartAsync(
        Guid userId, StartTimeEntryDto dto, CancellationToken ct = default)
    {
        var task = await _uow.Repository<TaskItemEntity>().GetByIdAsync(dto.TaskItemId, ct)
            ?? throw new EntityNotFoundException("Task", dto.TaskItemId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        // Auto-stop aktif timer
        var running = await _uow.TimeEntries.GetRunningByUserAsync(userId, ct);
        if (running is not null)
        {
            running.EndedAt = DateTime.UtcNow;
            running.DurationSeconds = (int)(running.EndedAt.Value - running.StartedAt).TotalSeconds;
            _uow.Repository<TimeEntry>().Update(running);
        }

        // Yeni timer
        var entry = new TimeEntry
        {
            TaskItemId = dto.TaskItemId,
            UserId = userId,
            StartedAt = DateTime.UtcNow,
            Note = dto.Note?.Trim(),
        };
        await _uow.Repository<TimeEntry>().AddAsync(entry, ct);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 4: broadcast (opsiyonel)
        // TODO Phase 3.11 (DUR 11): log activity
        return _mapper.Map<TimeEntryDto>(entry);
    }

    /// <summary>Timer durdurur. Zaten durmuşsa 422.</summary>
    public async Task<TimeEntryDto> StopAsync(
        Guid userId, Guid entryId, CancellationToken ct = default)
    {
        var entry = await _uow.TimeEntries.GetByIdAsync(entryId, ct)
            ?? throw new EntityNotFoundException("TimeEntry", entryId);

        if (entry.UserId != userId)
            throw new ForbiddenException("INSUFFICIENT_PERMISSIONS",
                "Yalnızca kendi timer'ınızı durdurabilirsiniz.");

        if (entry.EndedAt.HasValue)
            throw new BusinessRuleException("ENTRY_ALREADY_STOPPED",
                "Bu zaman kaydı zaten durdurulmuş.");

        entry.EndedAt = DateTime.UtcNow;
        entry.DurationSeconds = (int)(entry.EndedAt.Value - entry.StartedAt).TotalSeconds;
        _uow.Repository<TimeEntry>().Update(entry);
        await _uow.SaveChangesAsync(ct);

        return _mapper.Map<TimeEntryDto>(entry);
    }

    public async Task<TimeEntryDto?> GetRunningAsync(
        Guid userId, CancellationToken ct = default)
    {
        var entry = await _uow.TimeEntries.GetRunningByUserAsync(userId, ct);
        return entry is null ? null : _mapper.Map<TimeEntryDto>(entry);
    }

    public async Task<TimeEntrySummaryDto> GetByTaskAsync(
        Guid userId, Guid taskId, int page, int pageSize, CancellationToken ct = default)
    {
        var task = await _uow.Repository<TaskItemEntity>().GetByIdAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        var (entries, total, totalSeconds) = await _uow.TimeEntries
            .GetByTaskPagedAsync(taskId, page, pageSize, ct);

        var items = _mapper.Map<IReadOnlyList<TimeEntryDto>>(entries);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        return new TimeEntrySummaryDto(items, total, totalSeconds, page, pageSize, totalPages);
    }

    public async Task<TimeEntryDto> UpdateAsync(
        Guid userId, Guid entryId, UpdateTimeEntryDto dto, CancellationToken ct = default)
    {
        var entry = await _uow.TimeEntries.GetByIdAsync(entryId, ct)
            ?? throw new EntityNotFoundException("TimeEntry", entryId);

        if (entry.UserId != userId)
            throw new ForbiddenException("INSUFFICIENT_PERMISSIONS",
                "Yalnızca kendi zaman kayıtlarınızı düzenleyebilirsiniz.");

        entry.StartedAt = dto.StartedAt;
        entry.EndedAt = dto.EndedAt;
        entry.Note = dto.Note?.Trim();

        if (dto.EndedAt.HasValue)
            entry.DurationSeconds = (int)(dto.EndedAt.Value - dto.StartedAt).TotalSeconds;

        _uow.Repository<TimeEntry>().Update(entry);
        await _uow.SaveChangesAsync(ct);

        return _mapper.Map<TimeEntryDto>(entry);
    }

    public async Task DeleteAsync(Guid userId, Guid entryId, CancellationToken ct = default)
    {
        var entry = await _uow.TimeEntries.GetByIdAsync(entryId, ct)
            ?? throw new EntityNotFoundException("TimeEntry", entryId);

        // Owner silebilir (project Admin da silebilir — spec 12.6)
        if (entry.UserId != userId)
        {
            var task = await _uow.Repository<TaskItemEntity>().GetByIdAsync(entry.TaskItemId, ct)
                ?? throw new EntityNotFoundException("Task", entry.TaskItemId);
            await _auth.EnsureCanManageProjectAsync(userId, task.ProjectId, ct);
        }

        _uow.Repository<TimeEntry>().Remove(entry);
        await _uow.SaveChangesAsync(ct);
    }
}
