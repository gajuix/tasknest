using Microsoft.Extensions.Logging;
using TaskNest.Core.Entities;
using TaskNest.Core.Interfaces;
using TaskNest.Application.Storage;

namespace TaskNest.Application.BackgroundJobs;

public class AttachmentCleanupService : IAttachmentCleanupService
{
    private readonly IUnitOfWork _uow;
    private readonly IBlobStorageService _blobStorage;
    private readonly ILogger<AttachmentCleanupService> _logger;

    // appsettings'ten container adı okunabilir — MVP için sabit
    private const string ContainerName = "attachments";

    public AttachmentCleanupService(
        IUnitOfWork uow,
        IBlobStorageService blobStorage,
        ILogger<AttachmentCleanupService> logger)
    {
        _uow = uow;
        _blobStorage = blobStorage;
        _logger = logger;
    }

    public async Task CleanupAsync(CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.AddDays(-30);

        // IgnoreQueryFilters ile soft-deleted kayıtları çek (AttachmentRepository'de özel metot)
        var expiredAttachments = await _uow.Attachments.GetExpiredSoftDeletedAsync(cutoff, ct);

        if (!expiredAttachments.Any())
        {
            _logger.LogDebug("AttachmentCleanup: silinecek attachment bulunamadı.");
            return;
        }

        var deletedCount = 0;
        foreach (var attachment in expiredAttachments)
        {
            try
            {
                // Blob'u Azure'dan sil
                await _blobStorage.DeleteAsync(ContainerName, attachment.BlobPath, ct);
                // DB'den kalıcı sil
                _uow.Repository<Attachment>().HardRemove(attachment);
                deletedCount++;
            }
            catch (Exception ex)
            {
                // Tek blob hatası tüm job'ı durdurmasın; sonraki çalışmada tekrar denenecek
                _logger.LogWarning(ex,
                    "AttachmentCleanup: blob silinemedi (blobPath={BlobPath}).", attachment.BlobPath);
            }
        }

        if (deletedCount > 0)
            await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("AttachmentCleanup: {Count}/{Total} attachment kalıcı olarak silindi.",
            deletedCount, expiredAttachments.Count);
    }
}
