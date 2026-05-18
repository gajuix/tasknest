using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TaskNest.Application.Storage;

namespace TaskNest.Infrastructure.Storage;

/// <summary>
/// Azure Blob Storage implementasyonu.
/// Azurite (local emulator) için: AzureStorage:ConnectionString = "UseDevelopmentStorage=true"
/// Production için: gerçek Azure Blob Storage connection string.
/// </summary>
public class AzureBlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _serviceClient;
    private readonly ILogger<AzureBlobStorageService> _logger;

    public AzureBlobStorageService(
        IConfiguration config,
        ILogger<AzureBlobStorageService> logger)
    {
        var connectionString = config["AzureStorage:ConnectionString"]
            ?? "UseDevelopmentStorage=true";
        _serviceClient = new BlobServiceClient(connectionString);
        _logger = logger;
    }

    public async Task<string> UploadAsync(
        string containerName,
        string blobPath,
        Stream content,
        string contentType,
        CancellationToken ct = default)
    {
        var container = _serviceClient.GetBlobContainerClient(containerName);
        await container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: ct);

        var blobClient = container.GetBlobClient(blobPath);
        var headers = new BlobHttpHeaders { ContentType = contentType };
        await blobClient.UploadAsync(content, headers, cancellationToken: ct);

        _logger.LogInformation("Blob yüklendi: {BlobPath} ({ContentType})", blobPath, contentType);
        return blobClient.Uri.ToString();
    }

    public async Task<string> GenerateSasUrlAsync(
        string containerName,
        string blobPath,
        TimeSpan expiry,
        CancellationToken ct = default)
    {
        var container = _serviceClient.GetBlobContainerClient(containerName);
        var blobClient = container.GetBlobClient(blobPath);

        // Azurite ve production için uyumlu SAS üretimi
        if (blobClient.CanGenerateSasUri)
        {
            var sasUri = blobClient.GenerateSasUri(
                BlobSasPermissions.Read,
                DateTimeOffset.UtcNow.Add(expiry));
            return sasUri.ToString();
        }

        // Shared Access Key yoksa (managed identity senaryosu) URI döner
        _logger.LogWarning("SAS URI üretilemiyor, blob URI kullanılıyor: {BlobPath}", blobPath);
        return blobClient.Uri.ToString();
    }

    public async Task DeleteAsync(
        string containerName,
        string blobPath,
        CancellationToken ct = default)
    {
        var container = _serviceClient.GetBlobContainerClient(containerName);
        var blobClient = container.GetBlobClient(blobPath);
        var deleted = await blobClient.DeleteIfExistsAsync(cancellationToken: ct);

        if (deleted.Value)
            _logger.LogInformation("Blob silindi: {BlobPath}", blobPath);
    }
}
