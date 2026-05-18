namespace TaskNest.Application.Storage;

/// <summary>
/// Blob storage soyutlaması.
/// Implementation Infrastructure'da (AzureBlobStorageService).
/// Testlerde mock'lanır — gerçek Azure/Azurite bağlantısı gerekmez.
/// </summary>
public interface IBlobStorageService
{
    /// <summary>Dosyayı blob storage'a yükler ve blob URI döner.</summary>
    Task<string> UploadAsync(
        string containerName,
        string blobPath,
        Stream content,
        string contentType,
        CancellationToken ct = default);

    /// <summary>
    /// Okuma yetkili SAS URL üretir.
    /// Azurite ve gerçek Azure için çalışır.
    /// </summary>
    Task<string> GenerateSasUrlAsync(
        string containerName,
        string blobPath,
        TimeSpan expiry,
        CancellationToken ct = default);

    /// <summary>Blob'u siler. Blob yoksa sessiz geçer.</summary>
    Task DeleteAsync(string containerName, string blobPath, CancellationToken ct = default);
}
