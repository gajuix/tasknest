using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TaskNest.Application.Activity;
using TaskNest.Core.Entities;
using TaskNest.Core.Enums;
using TaskNest.Core.Interfaces;

namespace TaskNest.Tests.Activity;

public class ActivityLoggerTests
{
    private readonly Mock<IUnitOfWork> _uow;
    private readonly Mock<ITenantProvider> _tenantProvider;
    private readonly Mock<ILogger<ActivityLogger>> _logger;
    private readonly Mock<IGenericRepository<ActivityLog>> _logRepo;
    private readonly ActivityLogger _sut;

    public ActivityLoggerTests()
    {
        _uow = new Mock<IUnitOfWork>();
        _tenantProvider = new Mock<ITenantProvider>();
        _logger = new Mock<ILogger<ActivityLogger>>();
        _logRepo = new Mock<IGenericRepository<ActivityLog>>();

        var tenantId = Guid.NewGuid();
        _tenantProvider.Setup(p => p.TenantId).Returns(tenantId);
        _uow.Setup(u => u.Repository<ActivityLog>()).Returns(_logRepo.Object);
        _logRepo.Setup(r => r.AddAsync(It.IsAny<ActivityLog>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ActivityLog e, CancellationToken _) => e);

        _sut = new ActivityLogger(_uow.Object, _tenantProvider.Object, _logger.Object);
    }

    // ─── 1: Happy path — AddAsync çağrılır ────────────────────────────────

    [Fact]
    public async Task LogAsync_ValidParams_CallsAddAsync()
    {
        var actorId = Guid.NewGuid();
        var entityId = Guid.NewGuid();
        var projectId = Guid.NewGuid();

        await _sut.LogAsync(actorId, ActivityAction.Created, "Task", entityId, projectId);

        _logRepo.Verify(r => r.AddAsync(
            It.Is<ActivityLog>(l =>
                l.ActorUserId == actorId &&
                l.Action == ActivityAction.Created &&
                l.EntityType == "Task" &&
                l.EntityId == entityId &&
                l.ContextProjectId == projectId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── 2: TenantProvider null → Guid.Empty kullanılır ───────────────────

    [Fact]
    public async Task LogAsync_NullTenantId_UsesGuidEmpty()
    {
        _tenantProvider.Setup(p => p.TenantId).Returns((Guid?)null);

        await _sut.LogAsync(Guid.NewGuid(), ActivityAction.Updated, "Board", Guid.NewGuid());

        _logRepo.Verify(r => r.AddAsync(
            It.Is<ActivityLog>(l => l.TenantId == Guid.Empty),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    // ─── 3: AddAsync fırlatırsa exception propagate edilmez ───────────────

    [Fact]
    public async Task LogAsync_AddAsyncThrows_DoesNotPropagate()
    {
        _logRepo.Setup(r => r.AddAsync(It.IsAny<ActivityLog>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("DB error"));

        var act = async () => await _sut.LogAsync(
            Guid.NewGuid(), ActivityAction.Deleted, "Task", Guid.NewGuid());

        await act.Should().NotThrowAsync();
    }

    // ─── 4: WorkspaceId ve MetadataJson doğru set edilir ──────────────────

    [Fact]
    public async Task LogAsync_WithWorkspaceAndMetadata_SetsFields()
    {
        var actorId = Guid.NewGuid();
        var entityId = Guid.NewGuid();
        var wsId = Guid.NewGuid();
        const string meta = "{\"key\":\"value\"}";

        await _sut.LogAsync(actorId, ActivityAction.MemberAdded, "Workspace", entityId,
            contextWorkspaceId: wsId, metadataJson: meta);

        _logRepo.Verify(r => r.AddAsync(
            It.Is<ActivityLog>(l =>
                l.ContextWorkspaceId == wsId &&
                l.MetadataJson == meta &&
                l.ContextProjectId == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
