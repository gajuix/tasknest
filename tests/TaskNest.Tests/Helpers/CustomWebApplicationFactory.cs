using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TaskNest.Infrastructure.Data;

namespace TaskNest.Tests.Helpers;

/// <summary>
/// Integration testler için InMemory DB ve test yapılandırması kullanan WebApplicationFactory.
/// Her test sınıfı için IClassFixture olarak kullanılır; DB izolasyonu için DbName benzersizdir.
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public string DbName { get; } = Guid.NewGuid().ToString();

    // IHostBuilder üzerinden host yapılandırmasına build öncesi erişim
    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(cfg =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "TaskNest",
                ["Jwt:Audience"] = "TaskNest.Api",
                // Test için HMAC-SHA256 minimum 32 byte secret
                ["Jwt:SecretKey"] = "test-secret-key-min-32-chars-for-hmac-sha256-tests",
                ["Jwt:AccessTokenMinutes"] = "60",
                ["Jwt:RefreshTokenDays"] = "14",
                ["ConnectionStrings:DefaultConnection"] = $"InMemory_{DbName}",
                ["Cors:AllowedOrigins:0"] = "http://localhost:4200",
            });
        });

        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // SQL Server DbContext kaydını kaldır
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<TaskNestDbContext>));
            if (descriptor is not null)
                services.Remove(descriptor);

            // InMemory DB — her factory instance'ı ayrı DB kullanır (test izolasyonu)
            // InMemory provider transaction desteklemez; warning'ı hata yerine yoksay
            services.AddDbContext<TaskNestDbContext>(options =>
                options.UseInMemoryDatabase(DbName)
                       .ConfigureWarnings(w => w.Ignore(
                           Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)));
        });

        builder.UseEnvironment("Testing");
    }
}
