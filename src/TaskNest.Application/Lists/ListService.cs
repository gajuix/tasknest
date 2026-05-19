using AutoMapper;
using TaskNest.Application.Activity;
using TaskNest.Application.Authorization;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.List;
using TaskNest.Application.RealTime;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using BoardEntity = TaskNest.Core.Entities.Board;
using ListEntity = TaskNest.Core.Entities.List;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Application.Lists;

public class ListService : IListService
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IMapper _mapper;
    private readonly IBoardEventBroadcaster _broadcaster;
    private readonly IActivityLogger _activityLogger;

    public ListService(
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

    public async Task<ListDto> CreateAsync(Guid userId, CreateListDto dto, CancellationToken ct = default)
    {
        var board = await _uow.Boards.GetByIdAsync(dto.BoardId, ct)
            ?? throw new EntityNotFoundException("Board", dto.BoardId);

        await _auth.EnsureCanAccessProjectAsync(userId, board.ProjectId, ct);

        var maxPos = await _uow.Lists.GetMaxPositionByBoardAsync(dto.BoardId, ct);
        var position = PositionCalculator.Calculate(maxPos, null);

        var list = new ListEntity
        {
            BoardId = dto.BoardId,
            Name = dto.Name.Trim(),
            Color = dto.Color,
            Position = position,
            WipLimit = dto.WipLimit,
        };
        await _uow.Repository<ListEntity>().AddAsync(list, ct);
        await _activityLogger.LogAsync(userId, ActivityAction.Created, "List", list.Id,
            board.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var listDto = _mapper.Map<ListDto>(list);
        // Phase 3.9: broadcast ListCreated
        await _broadcaster.BroadcastListCreatedAsync(list.BoardId, listDto, ct);
        return listDto;
    }

    public async Task<ListDto> UpdateAsync(Guid userId, Guid listId, UpdateListDto dto, CancellationToken ct = default)
    {
        var list = await _uow.Lists.GetByIdAsync(listId, ct)
            ?? throw new EntityNotFoundException("List", listId);

        var board = await _uow.Boards.GetByIdAsync(list.BoardId, ct)
            ?? throw new EntityNotFoundException("Board", list.BoardId);

        await _auth.EnsureCanAccessProjectAsync(userId, board.ProjectId, ct);

        list.Name = dto.Name.Trim();
        list.Color = dto.Color;
        list.WipLimit = dto.WipLimit;
        _uow.Repository<ListEntity>().Update(list);
        await _activityLogger.LogAsync(userId, ActivityAction.Updated, "List", list.Id,
            board.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        var updatedDto = _mapper.Map<ListDto>(list);
        // Phase 3.9: broadcast ListUpdated
        await _broadcaster.BroadcastListUpdatedAsync(list.BoardId, updatedDto, ct);
        return updatedDto;
    }

    public async Task DeleteAsync(Guid userId, Guid listId, bool force, CancellationToken ct = default)
    {
        var list = await _uow.Lists.GetByIdAsync(listId, ct)
            ?? throw new EntityNotFoundException("List", listId);

        var board = await _uow.Boards.GetByIdAsync(list.BoardId, ct)
            ?? throw new EntityNotFoundException("Board", list.BoardId);

        await _auth.EnsureCanManageProjectAsync(userId, board.ProjectId, ct);

        var hasTasks = await _uow.Repository<TaskItemEntity>()
            .AnyAsync(t => t.ListId == listId && !t.IsCompleted, ct);

        if (hasTasks && !force)
            throw new BusinessRuleException("LIST_HAS_OPEN_TASKS",
                "Listede açık görevler var. Silmek için ?force=true parametresini kullanın.");

        if (hasTasks)
        {
            var tasks = await _uow.Repository<TaskItemEntity>()
                .FindAsync(t => t.ListId == listId, ct);
            foreach (var task in tasks)
                _uow.Repository<TaskItemEntity>().Remove(task);
        }

        var deletedBoardId = list.BoardId;
        _uow.Repository<ListEntity>().Remove(list);
        await _activityLogger.LogAsync(userId, ActivityAction.Deleted, "List", listId,
            board.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        // Phase 3.9: broadcast ListDeleted
        await _broadcaster.BroadcastListDeletedAsync(deletedBoardId, listId, ct);
    }

    /// <summary>
    /// Tek liste taşıma. Position algoritması:
    /// afterListId null → başa taşı (ilk elemanın yarısı).
    /// afterListId dolu → o listeden sonraya koy (avg ile hesapla).
    /// </summary>
    public async Task<ListDto> UpdatePositionAsync(
        Guid userId, Guid listId, ListPositionDto dto, CancellationToken ct = default)
    {
        var list = await _uow.Lists.GetByIdAsync(listId, ct)
            ?? throw new EntityNotFoundException("List", listId);

        var board = await _uow.Boards.GetByIdAsync(list.BoardId, ct)
            ?? throw new EntityNotFoundException("Board", list.BoardId);

        await _auth.EnsureCanAccessProjectAsync(userId, board.ProjectId, ct);

        var allLists = await _uow.Lists.GetByBoardOrderedAsync(list.BoardId, ct);
        var others = allLists.Where(l => l.Id != listId).OrderBy(l => l.Position).ToList();

        decimal? before = null;
        decimal? after = null;

        if (dto.AfterListId.HasValue)
        {
            var afterList = others.FirstOrDefault(l => l.Id == dto.AfterListId.Value);
            if (afterList is not null)
            {
                before = afterList.Position;
                var idx = others.IndexOf(afterList);
                after = idx + 1 < others.Count ? others[idx + 1].Position : null;
            }
        }
        else
        {
            // Başa taşı
            after = others.Count > 0 ? others[0].Position : null;
        }

        list.Position = PositionCalculator.Calculate(before, after);
        _uow.Repository<ListEntity>().Update(list);
        await _uow.SaveChangesAsync(ct);

        // Phase 3.9: broadcast — tüm listeyi sıralı ID'lerle bildir
        var allLists2 = await _uow.Lists.GetByBoardOrderedAsync(list.BoardId, ct);
        await _broadcaster.BroadcastListsReorderedAsync(
            list.BoardId, allLists2.Select(l => l.Id).ToList(), ct);
        return _mapper.Map<ListDto>(list);
    }

    /// <summary>
    /// Bulk reorder: tüm listeleri 100, 200, 300... olarak yeniden numaralandırır.
    /// </summary>
    public async Task ReorderAsync(Guid userId, ReorderListsDto dto, CancellationToken ct = default)
    {
        var board = await _uow.Boards.GetByIdAsync(dto.BoardId, ct)
            ?? throw new EntityNotFoundException("Board", dto.BoardId);

        await _auth.EnsureCanAccessProjectAsync(userId, board.ProjectId, ct);

        var lists = await _uow.Lists.GetByBoardOrderedAsync(dto.BoardId, ct);
        var listDict = lists.ToDictionary(l => l.Id);

        for (int i = 0; i < dto.OrderedListIds.Count; i++)
        {
            if (listDict.TryGetValue(dto.OrderedListIds[i], out var list))
            {
                list.Position = (i + 1) * 100m;
                _uow.Repository<ListEntity>().Update(list);
            }
        }

        await _uow.SaveChangesAsync(ct);

        // Phase 3.9: broadcast ListsReordered (bulk)
        await _broadcaster.BroadcastListsReorderedAsync(dto.BoardId, dto.OrderedListIds, ct);
    }
}
