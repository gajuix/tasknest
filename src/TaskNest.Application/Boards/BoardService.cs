using AutoMapper;
using TaskNest.Application.Activity;
using TaskNest.Application.Authorization;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Board;
using TaskNest.Core.Constants;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using BoardEntity = TaskNest.Core.Entities.Board;
using ListEntity = TaskNest.Core.Entities.List;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Application.Boards;

public class BoardService : IBoardService
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IMapper _mapper;
    private readonly IActivityLogger _activityLogger;

    public BoardService(IUnitOfWork uow, IWorkspaceAuthorizationService auth, IMapper mapper,
        IActivityLogger activityLogger)
    {
        _uow = uow;
        _auth = auth;
        _mapper = mapper;
        _activityLogger = activityLogger;
    }

    public async Task<IReadOnlyList<BoardDto>> GetByProjectAsync(
        Guid userId, Guid projectId, CancellationToken ct = default)
    {
        await _auth.EnsureCanAccessProjectAsync(userId, projectId, ct);

        var boards = await _uow.Boards.GetByProjectOrderedAsync(projectId, ct);
        return _mapper.Map<IReadOnlyList<BoardDto>>(boards);
    }

    /// <summary>
    /// Tüm liste ve task'larını tek sorguda döner (kanban rendering).
    /// Include zinciri: Lists → Tasks → AssigneeUser, TaskLabels → Label, Subtasks, Comments, Attachments.
    /// </summary>
    public async Task<BoardFullDto> GetFullAsync(
        Guid userId, Guid boardId, CancellationToken ct = default)
    {
        var board = await _uow.Boards.GetWithListsAndTasksAsync(boardId, ct)
            ?? throw new EntityNotFoundException("Board", boardId);

        await _auth.EnsureCanAccessProjectAsync(userId, board.ProjectId, ct);

        return _mapper.Map<BoardFullDto>(board);
    }

    /// <summary>
    /// Board oluşturur ve 3 default liste ekler: To Do / In Progress / Done.
    /// Position: mevcut son board + 100.
    /// </summary>
    public async Task<BoardDto> CreateAsync(
        Guid userId, CreateBoardDto dto, CancellationToken ct = default)
    {
        await _auth.EnsureCanAccessProjectAsync(userId, dto.ProjectId, ct);

        var maxPos = await _uow.Boards.GetMaxPositionByProjectAsync(dto.ProjectId, ct);
        var position = PositionCalculator.Calculate(maxPos, null);

        var board = new BoardEntity
        {
            ProjectId = dto.ProjectId,
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            Position = position,
            CreatedByUserId = userId,
        };
        await _uow.Repository<BoardEntity>().AddAsync(board, ct);

        // 3 default liste
        var defaultLists = new[]
        {
            new ListEntity { BoardId = board.Id, Name = "To Do",       Color = "#94A3B8", Position = 100m },
            new ListEntity { BoardId = board.Id, Name = "In Progress", Color = "#3B82F6", Position = 200m },
            new ListEntity { BoardId = board.Id, Name = "Done",        Color = "#22C55E", Position = 300m },
        };
        foreach (var list in defaultLists)
            await _uow.Repository<ListEntity>().AddAsync(list, ct);

        await _activityLogger.LogAsync(userId, ActivityAction.Created, "Board", board.Id,
            dto.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        return _mapper.Map<BoardDto>(board);
    }

    public async Task<BoardDto> UpdateAsync(
        Guid userId, Guid boardId, UpdateBoardDto dto, CancellationToken ct = default)
    {
        var board = await _uow.Boards.GetByIdAsync(boardId, ct)
            ?? throw new EntityNotFoundException("Board", boardId);

        await _auth.EnsureCanAccessProjectAsync(userId, board.ProjectId, ct);

        board.Name = dto.Name.Trim();
        board.Description = dto.Description?.Trim();
        _uow.Repository<BoardEntity>().Update(board);
        await _activityLogger.LogAsync(userId, ActivityAction.Updated, "Board", board.Id,
            board.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        return _mapper.Map<BoardDto>(board);
    }

    public async Task DeleteAsync(Guid userId, Guid boardId, CancellationToken ct = default)
    {
        var board = await _uow.Boards.GetByIdAsync(boardId, ct)
            ?? throw new EntityNotFoundException("Board", boardId);

        await _auth.EnsureCanManageProjectAsync(userId, board.ProjectId, ct);

        await CascadeDeleteBoardContentAsync(boardId, ct);
        _uow.Repository<BoardEntity>().Remove(board);
        await _activityLogger.LogAsync(userId, ActivityAction.Deleted, "Board", boardId,
            board.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<BoardDto> UpdatePositionAsync(
        Guid userId, Guid boardId, BoardPositionDto dto, CancellationToken ct = default)
    {
        var board = await _uow.Boards.GetByIdAsync(boardId, ct)
            ?? throw new EntityNotFoundException("Board", boardId);

        await _auth.EnsureCanAccessProjectAsync(userId, board.ProjectId, ct);

        var allBoards = await _uow.Boards.GetByProjectOrderedAsync(board.ProjectId, ct);
        // Taşınan board hariç sıralı liste
        var others = allBoards.Where(b => b.Id != boardId).OrderBy(b => b.Position).ToList();

        decimal? before = null;
        decimal? after = null;

        if (dto.AfterBoardId.HasValue)
        {
            var afterBoard = others.FirstOrDefault(b => b.Id == dto.AfterBoardId.Value);
            if (afterBoard is not null)
            {
                before = afterBoard.Position;
                var idx = others.IndexOf(afterBoard);
                after = idx + 1 < others.Count ? others[idx + 1].Position : null;
            }
        }
        else
        {
            // Başa taşı
            after = others.Count > 0 ? others[0].Position : null;
        }

        board.Position = PositionCalculator.Calculate(before, after);
        _uow.Repository<BoardEntity>().Update(board);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3: broadcast position change
        return _mapper.Map<BoardDto>(board);
    }

    // ─── Yardımcı ─────────────────────────────────────────────────────────

    private async Task CascadeDeleteBoardContentAsync(Guid boardId, CancellationToken ct)
    {
        var lists = await _uow.Repository<ListEntity>()
            .FindAsync(l => l.BoardId == boardId, ct);

        foreach (var list in lists)
        {
            var tasks = await _uow.Repository<TaskItemEntity>()
                .FindAsync(t => t.ListId == list.Id, ct);

            foreach (var task in tasks)
                _uow.Repository<TaskItemEntity>().Remove(task);

            _uow.Repository<ListEntity>().Remove(list);
        }
    }
}
