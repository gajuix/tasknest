using AutoMapper;
using TaskNest.Application.Authorization;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.ActivityLog;
using TaskNest.Core.Interfaces;

namespace TaskNest.Application.Activity;

public class ActivityService : IActivityService
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IMapper _mapper;

    public ActivityService(IUnitOfWork uow, IWorkspaceAuthorizationService auth, IMapper mapper)
    {
        _uow = uow;
        _auth = auth;
        _mapper = mapper;
    }

    public async Task<PagedResultDto<ActivityLogDto>> GetByProjectAsync(
        Guid userId, Guid projectId, int page, int pageSize, CancellationToken ct = default)
    {
        await _auth.EnsureCanAccessProjectAsync(userId, projectId, ct);

        var (items, total) = await _uow.ActivityLogs.GetByProjectPagedAsync(projectId, page, pageSize, ct);
        var dtos = _mapper.Map<IReadOnlyList<ActivityLogDto>>(items);
        return new PagedResultDto<ActivityLogDto>(dtos, total, page, pageSize,
            (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<PagedResultDto<ActivityLogDto>> GetByUserAsync(
        Guid userId, int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await _uow.ActivityLogs.GetByUserPagedAsync(userId, page, pageSize, ct);
        var dtos = _mapper.Map<IReadOnlyList<ActivityLogDto>>(items);
        return new PagedResultDto<ActivityLogDto>(dtos, total, page, pageSize,
            (int)Math.Ceiling(total / (double)pageSize));
    }
}
