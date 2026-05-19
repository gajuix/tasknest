using AutoMapper;
using TaskNest.Application.Activity;
using TaskNest.Application.Authorization;
using TaskNest.Application.Common;
using TaskNest.Application.DTOs.Comment;
using TaskNest.Application.RealTime;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;

namespace TaskNest.Application.Comments;

public class CommentService : ICommentService
{
    private readonly IUnitOfWork _uow;
    private readonly IWorkspaceAuthorizationService _auth;
    private readonly IMapper _mapper;
    private readonly IBoardEventBroadcaster _broadcaster;
    private readonly IActivityLogger _activityLogger;

    public CommentService(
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

    /// <summary>
    /// Yorum oluşturur ve @mention'ları çözümleyerek Notification yazar.
    /// Self-mention filtrelenir — kullanıcı kendini etiketlemiş olsa bile bildirim gitmez.
    /// </summary>
    public async Task<CommentDto> CreateAsync(
        Guid userId, CreateCommentDto dto, CancellationToken ct = default)
    {
        var task = await _uow.Repository<TaskItemEntity>().GetByIdAsync(dto.TaskItemId, ct)
            ?? throw new EntityNotFoundException("Task", dto.TaskItemId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        // Author bilgisi (Notification ve yorum yanıtı için)
        var author = await _uow.Users.GetByIdAsync(userId, ct)
            ?? throw new EntityNotFoundException("User", userId);

        var comment = new Comment
        {
            TaskItemId = dto.TaskItemId,
            AuthorUserId = userId,
            Body = dto.Body,
            ReplyToCommentId = dto.ReplyToCommentId,
        };
        await _uow.Repository<Comment>().AddAsync(comment, ct);

        // Mention parsing + notification
        var mentions = MentionParser.ExtractMentions(dto.Body);
        if (mentions.Any())
        {
            var mentionedUsers = await MentionParser.ResolveMentionsAsync(
                mentions, task.ProjectId, _uow.Projects, ct);

            var authorName = $"{author.FirstName} {author.LastName}";
            var bodyPreview = dto.Body.Length > 150 ? dto.Body[..150] + "..." : dto.Body;

            foreach (var mentioned in mentionedUsers)
            {
                // Self-mention → bildirim yok
                if (mentioned.Id == userId) continue;

                var notification = new Notification
                {
                    TenantId = task.TenantId,
                    RecipientUserId = mentioned.Id,
                    ActorUserId = userId,
                    Type = NotificationType.Mention,
                    Title = $"{authorName} sizi bir yorumda etiketledi",
                    Body = bodyPreview,
                    Link = $"/projects/{task.ProjectId}/tasks/{task.Id}",
                    RelatedTaskItemId = task.Id,
                    RelatedProjectId = task.ProjectId,
                };
                await _uow.Repository<Notification>().AddAsync(notification, ct);
            }
        }

        await _activityLogger.LogAsync(userId, ActivityAction.CommentAdded, "Comment", comment.Id,
            task.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);

        // Author bilgisini manuel set et (include olmadığı için)
        comment.AuthorUser = author;
        var commentDto = _mapper.Map<CommentDto>(comment);

        // Phase 3.9: broadcast CommentAdded — BoardId'yi Task → List üzerinden bul
        var commentList = await _uow.Lists.GetByIdAsync(task.ListId, ct);
        if (commentList is not null)
            await _broadcaster.BroadcastCommentAddedAsync(commentList.BoardId, commentDto, ct);

        return commentDto;
    }

    public async Task<PagedResultDto<CommentDto>> GetByTaskAsync(
        Guid userId, Guid taskId, int page, int pageSize, CancellationToken ct = default)
    {
        var task = await _uow.Repository<TaskItemEntity>().GetByIdAsync(taskId, ct)
            ?? throw new EntityNotFoundException("Task", taskId);

        await _auth.EnsureCanAccessProjectAsync(userId, task.ProjectId, ct);

        var (comments, total) = await _uow.Comments.GetByTaskPagedAsync(taskId, page, pageSize, ct);
        var items = _mapper.Map<IReadOnlyList<CommentDto>>(comments);
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        return new PagedResultDto<CommentDto>(items, total, page, pageSize, totalPages);
    }

    public async Task<CommentDto> UpdateAsync(
        Guid userId, Guid commentId, UpdateCommentDto dto, CancellationToken ct = default)
    {
        var comment = await _uow.Comments.GetByIdWithAuthorAsync(commentId, ct)
            ?? throw new EntityNotFoundException("Comment", commentId);

        // SADECE author kendi yorumunu düzenleyebilir
        if (comment.AuthorUserId != userId)
            throw new ForbiddenException("INSUFFICIENT_PERMISSIONS",
                "Yalnızca yorum sahibi düzenleyebilir.");

        comment.Body = dto.Body;
        comment.IsEdited = true;
        _uow.Repository<Comment>().Update(comment);
        await _uow.SaveChangesAsync(ct);

        // TODO Phase 3.9: CommentUpdated broadcast — Phase 4'te eklenecek (scope dışı)
        return _mapper.Map<CommentDto>(comment);
    }

    public async Task DeleteAsync(
        Guid userId, Guid commentId, CancellationToken ct = default)
    {
        var comment = await _uow.Comments.GetByIdWithAuthorAsync(commentId, ct)
            ?? throw new EntityNotFoundException("Comment", commentId);

        // Author VEYA project Admin silebilir
        if (comment.AuthorUserId != userId)
        {
            var task = await _uow.Repository<TaskItemEntity>().GetByIdAsync(comment.TaskItemId, ct)
                ?? throw new EntityNotFoundException("Task", comment.TaskItemId);

            await _auth.EnsureCanManageProjectAsync(userId, task.ProjectId, ct);
        }

        var commentTaskId = comment.TaskItemId;
        _uow.Repository<Comment>().Remove(comment);

        // Task'ı yeniden çek (soft-delete sonrası ProjectId'ye erişim için)
        var commentTask = await _uow.Repository<TaskItemEntity>().GetByIdAsync(commentTaskId, ct);
        await _activityLogger.LogAsync(userId, ActivityAction.CommentDeleted, "Comment", comment.Id,
            commentTask?.ProjectId, ct: ct);
        await _uow.SaveChangesAsync(ct);
    }
}
