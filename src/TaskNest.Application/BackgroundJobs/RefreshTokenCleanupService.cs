using Microsoft.Extensions.Logging;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;

namespace TaskNest.Application.BackgroundJobs;

public class RefreshTokenCleanupService : IRefreshTokenCleanupService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<RefreshTokenCleanupService> _logger;

    public RefreshTokenCleanupService(IUnitOfWork uow, ILogger<RefreshTokenCleanupService> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public async Task CleanupAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        // 30 günden eski revoke edilmiş token'lar
        var revokeCutoff = now.AddDays(-30);

        var expiredTokens = await _uow.Repository<RefreshToken>().FindAsync(
            t => t.ExpiresAt < now ||
                 (t.RevokedAt.HasValue && t.RevokedAt < revokeCutoff),
            ct);

        if (!expiredTokens.Any())
        {
            _logger.LogDebug("RefreshTokenCleanup: silinecek token bulunamadı.");
            return;
        }

        foreach (var token in expiredTokens)
            _uow.Repository<RefreshToken>().HardRemove(token);

        await _uow.SaveChangesAsync(ct);
        _logger.LogInformation("RefreshTokenCleanup: {Count} token kalıcı olarak silindi.", expiredTokens.Count);
    }
}
