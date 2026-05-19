namespace TaskNest.Application.BackgroundJobs;

/// <summary>Soft-delete edilmiş, 30 günden eski attachment'ları blob'dan ve DB'den kalıcı olarak siler.</summary>
public interface IAttachmentCleanupService
{
    Task CleanupAsync(CancellationToken ct = default);
}
