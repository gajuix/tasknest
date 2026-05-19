using TaskNest.Application.BackgroundJobs;

namespace TaskNest.Api.BackgroundJobs;

/// <summary>Hangfire job wrapper'ı. İş mantığı IRefreshTokenCleanupService'te.</summary>
public class RefreshTokenCleanupJob
{
    private readonly IRefreshTokenCleanupService _service;

    public RefreshTokenCleanupJob(IRefreshTokenCleanupService service) => _service = service;

    public async Task ExecuteAsync() => await _service.CleanupAsync();
}
