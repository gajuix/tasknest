using TaskNest.Application.BackgroundJobs;

namespace TaskNest.Api.BackgroundJobs;

/// <summary>Hangfire job wrapper'ı. İş mantığı IAttachmentCleanupService'te.</summary>
public class AttachmentBlobCleanupJob
{
    private readonly IAttachmentCleanupService _service;

    public AttachmentBlobCleanupJob(IAttachmentCleanupService service) => _service = service;

    public async Task ExecuteAsync() => await _service.CleanupAsync();
}
