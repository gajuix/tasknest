using Microsoft.Extensions.Diagnostics.HealthChecks;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Api.HealthChecks;

/// <summary>EF Core DbContext üzerinden DB erişilebilirlik kontrolü.</summary>
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly TaskNestDbContext _context;

    public DatabaseHealthCheck(TaskNestDbContext context) => _context = context;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken ct = default)
    {
        try
        {
            var canConnect = await _context.Database.CanConnectAsync(ct);
            return canConnect
                ? HealthCheckResult.Healthy("Veritabanı erişilebilir.")
                : HealthCheckResult.Unhealthy("Veritabanına bağlanılamadı.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"Veritabanı hatası: {ex.Message}");
        }
    }
}
