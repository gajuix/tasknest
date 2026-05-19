using Azure.Storage.Blobs;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TaskNest.Api.HealthChecks;

/// <summary>Azure Blob Storage / Azurite erişilebilirlik kontrolü.</summary>
public class BlobStorageHealthCheck : IHealthCheck
{
    private readonly IConfiguration _config;

    public BlobStorageHealthCheck(IConfiguration config) => _config = config;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken ct = default)
    {
        var connStr = _config["AzureStorage:ConnectionString"];
        if (string.IsNullOrEmpty(connStr))
            return HealthCheckResult.Degraded("AzureStorage:ConnectionString yapılandırılmamış.");

        try
        {
            var client = new BlobServiceClient(connStr);
            await client.GetPropertiesAsync(ct);
            return HealthCheckResult.Healthy("Azure Blob Storage erişilebilir.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded($"Azure Blob Storage erişilemiyor: {ex.Message}");
        }
    }
}
