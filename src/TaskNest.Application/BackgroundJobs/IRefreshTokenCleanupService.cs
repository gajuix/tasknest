namespace TaskNest.Application.BackgroundJobs;

/// <summary>Süresi dolmuş ve iptal edilmiş refresh token'ları DB'den kalıcı olarak siler.</summary>
public interface IRefreshTokenCleanupService
{
    Task CleanupAsync(CancellationToken ct = default);
}
