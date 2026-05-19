using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Activity;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Authorization;
using TaskNest.Core.Enums;
using TaskNest.Application.Comments;
using TaskNest.Application.DTOs.Comment;
using TaskNest.Application.Mappings;
using TaskNest.Application.RealTime;
using TaskNest.Core.Entities;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;
using CommentEntity = TaskNest.Core.Entities.Comment;
using NotificationEntity = TaskNest.Core.Entities.Notification;
using ProjectMemberEntity = TaskNest.Core.Entities.ProjectMember;
using TaskItemEntity = TaskNest.Core.Entities.TaskItem;
using UserEntity = TaskNest.Core.Entities.User;

namespace TaskNest.Tests.Comments;

public class CommentServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<IWorkspaceAuthorizationService> _auth;
    private readonly Mock<IBoardEventBroadcaster> _broadcaster;
    private readonly Mock<IActivityLogger> _activityLogger;
    private readonly IMapper _mapper;
    private readonly CommentService _sut;

    private readonly Mock<IUserRepository> _userRepo;
    private readonly Mock<IProjectRepository> _projectRepo;
    private readonly Mock<ICommentRepository> _commentRepo;
    private readonly Mock<IListRepository> _listRepo;
    private readonly Mock<IGenericRepository<CommentEntity>> _commentGenericRepo;
    private readonly Mock<IGenericRepository<TaskItemEntity>> _taskRepo;
    private readonly Mock<IGenericRepository<NotificationEntity>> _notifRepo;

    public CommentServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _auth = new Mock<IWorkspaceAuthorizationService>();
        _broadcaster = new Mock<IBoardEventBroadcaster>();
        _broadcaster.Setup(b => b.BroadcastCommentAddedAsync(It.IsAny<Guid>(), It.IsAny<CommentDto>(), It.IsAny<CancellationToken>())).Returns(System.Threading.Tasks.Task.CompletedTask);
        _activityLogger = new Mock<IActivityLogger>();
        _activityLogger.Setup(a => a.LogAsync(It.IsAny<Guid>(), It.IsAny<ActivityAction>(),
            It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<Guid?>(),
            It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        _userRepo = new Mock<IUserRepository>();
        _projectRepo = new Mock<IProjectRepository>();
        _commentRepo = new Mock<ICommentRepository>();
        _listRepo = new Mock<IListRepository>();
        _commentGenericRepo = new Mock<IGenericRepository<CommentEntity>>();
        _taskRepo = new Mock<IGenericRepository<TaskItemEntity>>();
        _notifRepo = new Mock<IGenericRepository<NotificationEntity>>();

        _uow.Setup(u => u.Users).Returns(_userRepo.Object);
        _uow.Setup(u => u.Projects).Returns(_projectRepo.Object);
        _uow.Setup(u => u.Comments).Returns(_commentRepo.Object);
        _uow.Setup(u => u.Lists).Returns(_listRepo.Object);
        _uow.Setup(u => u.Repository<CommentEntity>()).Returns(_commentGenericRepo.Object);
        _uow.Setup(u => u.Repository<TaskItemEntity>()).Returns(_taskRepo.Object);
        _uow.Setup(u => u.Repository<NotificationEntity>()).Returns(_notifRepo.Object);
        // Default: list bulunamadı → broadcast atlanır
        _listRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Core.Entities.List?)null);

        _commentGenericRepo.Setup(r => r.AddAsync(It.IsAny<CommentEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CommentEntity e, CancellationToken _) => e);
        _notifRepo.Setup(r => r.AddAsync(It.IsAny<NotificationEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((NotificationEntity e, CancellationToken _) => e);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<CommentMappingProfile>();
        });
        _mapper = config.CreateMapper();
        _sut = new CommentService(_uow.Object, _auth.Object, _mapper, _broadcaster.Object,
            _activityLogger.Object);
    }

    private TaskItemEntity MakeTask(Guid? tenantId = null) => new()
    {
        Id = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        TenantId = tenantId ?? Guid.NewGuid(),
        Title = "T", Position = 100m, ListId = Guid.NewGuid(),
        CreatedByUserId = Guid.NewGuid(),
        Subtasks = new List<Subtask>(), TaskLabels = new List<TaskLabel>(),
        TimeEntries = new List<TimeEntry>(), Comments = new List<CommentEntity>(),
        Attachments = new List<Attachment>(), ExternalUuid = Guid.NewGuid().ToString(),
    };

    private UserEntity MakeUser(string first, string last, string email = "") =>
        new()
        {
            Id = Guid.NewGuid(), TenantId = Guid.NewGuid(),
            FirstName = first, LastName = last,
            Email = string.IsNullOrEmpty(email) ? $"{first.ToLower()}@test.com" : email,
            PasswordHash = "hash", TenantRole = "Member",
        };

    // ─── 1: Create — no mentions ──────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_NoMentions_CreatesOnlyComment()
    {
        var task = MakeTask();
        var author = MakeUser("Ada", "Lo");

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _userRepo.Setup(r => r.GetByIdAsync(author.Id, It.IsAny<CancellationToken>())).ReturnsAsync(author);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);
        _projectRepo.Setup(r => r.GetMembersAsync(task.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ProjectMemberEntity>());

        var result = await _sut.CreateAsync(author.Id, new CreateCommentDto(task.Id, "Plain comment"));

        result.Body.Should().Be("Plain comment");
        _notifRepo.Verify(r => r.AddAsync(It.IsAny<NotificationEntity>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ─── 2: Create — with mention → creates notification ──────────────────

    [Fact]
    public async Task CreateAsync_WithMention_CreatesNotification()
    {
        var tenantId = Guid.NewGuid();
        var task = MakeTask(tenantId);
        var author = MakeUser("Ada", "Lo");
        var mentioned = MakeUser("Ahmet", "Yilmaz", "ahmet@test.com");

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _userRepo.Setup(r => r.GetByIdAsync(author.Id, It.IsAny<CancellationToken>())).ReturnsAsync(author);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        // Proje üyesi olarak mentioned user
        var membership = new ProjectMemberEntity { UserId = mentioned.Id, ProjectId = task.ProjectId, Role = "Member" };
        membership.User = mentioned;
        _projectRepo.Setup(r => r.GetMembersAsync(task.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ProjectMemberEntity> { membership });

        // @ahmet.yilmaz mention
        var result = await _sut.CreateAsync(author.Id,
            new CreateCommentDto(task.Id, "@ahmet.yilmaz bakabilir misin?"));

        _notifRepo.Verify(r => r.AddAsync(
            It.Is<NotificationEntity>(n => n.RecipientUserId == mentioned.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── 3: Create — self-mention → no notification ────────────────────────

    [Fact]
    public async Task CreateAsync_SelfMention_DoesNotNotifySelf()
    {
        var task = MakeTask();
        var author = MakeUser("Ada", "Lovelace", "ada@test.com");

        _taskRepo.Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>())).ReturnsAsync(task);
        _userRepo.Setup(r => r.GetByIdAsync(author.Id, It.IsAny<CancellationToken>())).ReturnsAsync(author);
        _auth.Setup(a => a.EnsureCanAccessProjectAsync(It.IsAny<Guid>(), task.ProjectId, It.IsAny<CancellationToken>()))
            .Returns(System.Threading.Tasks.Task.CompletedTask);

        var selfMembership = new ProjectMemberEntity { UserId = author.Id, ProjectId = task.ProjectId, Role = "Admin" };
        selfMembership.User = author;
        _projectRepo.Setup(r => r.GetMembersAsync(task.ProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ProjectMemberEntity> { selfMembership });

        // Kullanıcı kendini etiketiyor
        await _sut.CreateAsync(author.Id, new CreateCommentDto(task.Id, "@ada.lovelace kendi kendine"));

        // Self-mention → bildirim yok
        _notifRepo.Verify(r => r.AddAsync(It.IsAny<NotificationEntity>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ─── 4: Update — as author → succeeds ─────────────────────────────────

    [Fact]
    public async Task UpdateAsync_AsAuthor_Succeeds()
    {
        var authorId = Guid.NewGuid();
        var comment = new CommentEntity
        {
            Id = Guid.NewGuid(), TaskItemId = Guid.NewGuid(),
            AuthorUserId = authorId, Body = "Old", IsEdited = false,
        };

        _commentRepo.Setup(r => r.GetByIdWithAuthorAsync(comment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        var result = await _sut.UpdateAsync(authorId, comment.Id, new UpdateCommentDto("Updated"));

        result.Body.Should().Be("Updated");
        result.IsEdited.Should().BeTrue();
    }

    // ─── 5: Update — non-author → ForbiddenException ──────────────────────

    [Fact]
    public async Task UpdateAsync_NonAuthor_ThrowsForbiddenException()
    {
        var comment = new CommentEntity
        {
            Id = Guid.NewGuid(), TaskItemId = Guid.NewGuid(),
            AuthorUserId = Guid.NewGuid(), Body = "Original", IsEdited = false,
        };

        _commentRepo.Setup(r => r.GetByIdWithAuthorAsync(comment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        var otherUserId = Guid.NewGuid(); // Farklı kullanıcı
        var act = async () => await _sut.UpdateAsync(otherUserId, comment.Id, new UpdateCommentDto("Hacked"));

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // ─── 6: Delete — as author → succeeds ─────────────────────────────────

    [Fact]
    public async Task DeleteAsync_AsAuthor_Succeeds()
    {
        var authorId = Guid.NewGuid();
        var comment = new CommentEntity
        {
            Id = Guid.NewGuid(), TaskItemId = Guid.NewGuid(), AuthorUserId = authorId, Body = "Hi",
        };

        _commentRepo.Setup(r => r.GetByIdWithAuthorAsync(comment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);

        await _sut.DeleteAsync(authorId, comment.Id);

        _commentGenericRepo.Verify(r => r.Remove(It.IsAny<CommentEntity>()), Times.Once);
    }

    // ─── 7: Delete — non-author, non-admin → ForbiddenException ──────────

    [Fact]
    public async Task DeleteAsync_NonAuthorNonAdmin_ThrowsForbiddenException()
    {
        var comment = new CommentEntity
        {
            Id = Guid.NewGuid(), TaskItemId = Guid.NewGuid(),
            AuthorUserId = Guid.NewGuid(), Body = "Hi",
        };
        var task = MakeTask();
        task.Id = comment.TaskItemId;

        _commentRepo.Setup(r => r.GetByIdWithAuthorAsync(comment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(comment);
        _taskRepo.Setup(r => r.GetByIdAsync(comment.TaskItemId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);
        _auth.Setup(a => a.EnsureCanManageProjectAsync(It.IsAny<Guid>(), task.ProjectId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ForbiddenException("INSUFFICIENT_PERMISSIONS", "Yetkisiz."));

        var otherUserId = Guid.NewGuid();
        var act = async () => await _sut.DeleteAsync(otherUserId, comment.Id);

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
