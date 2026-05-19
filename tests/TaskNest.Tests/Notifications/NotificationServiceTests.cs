using AutoMapper;
using FluentAssertions;
using Moq;
using TaskNest.Application.Auth.Mappings;
using TaskNest.Application.Mappings;
using TaskNest.Application.Notifications;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Exceptions;
using TaskNest.Core.Interfaces;

namespace TaskNest.Tests.Notifications;

public class NotificationServiceTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly IMapper _mapper;
    private readonly NotificationService _sut;

    private readonly Mock<INotificationRepository> _notifRepo;
    private readonly Mock<IGenericRepository<Notification>> _notifGenericRepo;

    public NotificationServiceTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _notifRepo = new Mock<INotificationRepository>();
        _notifGenericRepo = new Mock<IGenericRepository<Notification>>();

        _uow.Setup(u => u.Notifications).Returns(_notifRepo.Object);
        _uow.Setup(u => u.Repository<Notification>()).Returns(_notifGenericRepo.Object);

        _notifGenericRepo.Setup(r => r.AddAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Notification e, CancellationToken _) => e);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<AuthMappingProfile>();
            cfg.AddProfile<NotificationMappingProfile>();
        });
        _mapper = config.CreateMapper();
        _sut = new NotificationService(_uow.Object, _mapper);
    }

    private Notification MakeNotification(Guid recipientId, bool isRead = false) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = Guid.NewGuid(),
        RecipientUserId = recipientId,
        ActorUserId = Guid.NewGuid(),
        Type = NotificationType.Mention,
        Title = "Test",
        Body = "Test body",
        IsRead = isRead,
    };

    // ─── 1: GetUnreadCountAsync → doğru sayı döner ────────────────────────

    [Fact]
    public async Task GetUnreadCountAsync_ReturnsCount()
    {
        var userId = Guid.NewGuid();
        _notifRepo.Setup(r => r.CountUnreadByUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        var result = await _sut.GetUnreadCountAsync(userId);

        result.Count.Should().Be(5);
    }

    // ─── 2: MarkAsReadAsync → IsRead=true, ReadAt set ────────────────────

    [Fact]
    public async Task MarkAsReadAsync_OwnNotification_MarksRead()
    {
        var userId = Guid.NewGuid();
        var notif = MakeNotification(userId);

        _notifGenericRepo.Setup(r => r.GetByIdAsync(notif.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notif);

        await _sut.MarkAsReadAsync(userId, notif.Id);

        notif.IsRead.Should().BeTrue();
        notif.ReadAt.Should().NotBeNull();
        _notifGenericRepo.Verify(r => r.Update(notif), Times.Once);
    }

    // ─── 3: MarkAsReadAsync başka kullanıcı → ForbiddenException ─────────

    [Fact]
    public async Task MarkAsReadAsync_DifferentUser_ThrowsForbiddenException()
    {
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var notif = MakeNotification(ownerId);

        _notifGenericRepo.Setup(r => r.GetByIdAsync(notif.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notif);

        var act = async () => await _sut.MarkAsReadAsync(otherId, notif.Id);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    // ─── 4: DeleteAsync başka kullanıcı → ForbiddenException ─────────────

    [Fact]
    public async Task DeleteAsync_DifferentUser_ThrowsForbiddenException()
    {
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var notif = MakeNotification(ownerId);

        _notifGenericRepo.Setup(r => r.GetByIdAsync(notif.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(notif);

        var act = async () => await _sut.DeleteAsync(otherId, notif.Id);

        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
