using System.IdentityModel.Tokens.Jwt;
using System.Net.Mime;
using System.Text;
using System.Text.Json;
using AspNetCoreRateLimit;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;
using TaskNest.Api.BackgroundJobs;
using TaskNest.Api.Filters;
using TaskNest.Api.HealthChecks;
using TaskNest.Api.Hubs;
using TaskNest.Api.Middleware;
using TaskNest.Api.Services;
using TaskNest.Application;
using TaskNest.Application.RealTime;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure;
using TaskNest.Infrastructure.MultiTenancy;

// ─── Serilog bootstrap logger ───────────────────────────────────────────────
// "sub" → ClaimTypes.NameIdentifier otomatik dönüşümünü kapat; kısa claim adları korunur
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ─── Serilog ────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .WriteTo.Console());

    // ─── Application + Infrastructure ───────────────────────────────────────
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // ─── CurrentUser ────────────────────────────────────────────────────────
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, CurrentUser>();

    // ─── JWT Bearer Auth ────────────────────────────────────────────────────
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            var jwtSection = builder.Configuration.GetSection("Jwt");
            var secretKey = jwtSection["SecretKey"] ?? string.Empty;

            options.MapInboundClaims = false;

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSection["Issuer"],
                ValidAudience = jwtSection["Audience"],
                IssuerSigningKey = secretKey.Length > 0
                    ? new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
                    : new SymmetricSecurityKey(new byte[32]),
                RoleClaimType = "role",
                NameClaimType = "sub",
                ClockSkew = TimeSpan.FromSeconds(30),
            };

            // SignalR için query string token desteği
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = ctx =>
                {
                    var accessToken = ctx.Request.Query["access_token"];
                    if (!string.IsNullOrEmpty(accessToken) &&
                        ctx.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                    {
                        ctx.Token = accessToken;
                    }
                    return Task.CompletedTask;
                },
            };
        });

    builder.Services.AddAuthorization();

    // ─── SignalR ─────────────────────────────────────────────────────────────
    builder.Services.AddSignalR();
    builder.Services.AddScoped<IBoardEventBroadcaster, BoardEventBroadcaster>();

    // ─── Controllers ────────────────────────────────────────────────────────
    builder.Services.AddControllers(options =>
        options.Filters.Add<ValidationActionFilter>());
    builder.Services.AddScoped<ValidationActionFilter>();

    // ─── Swagger ────────────────────────────────────────────────────────────
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "TaskNest API",
            Version = "v1",
            Description = "Multi-tenant SaaS project management platform — real-time kanban, " +
                          "RBAC, file storage, time tracking, activity audit log.",
            Contact = new OpenApiContact
            {
                Name = "Emir Kaan Yapıcı",
                Url = new Uri("https://www.linkedin.com/in/emirkaanyapici"),
            },
            License = new OpenApiLicense { Name = "MIT" },
        });

        // Swagger UI'da Bearer token girişi için güvenlik tanımı
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "JWT token girin. Örnek: 'eyJhbGc...'",
        });
        c.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer",
                    },
                },
                Array.Empty<string>()
            },
        });

        // XML doc dosyasını dahil et (controller action açıklamaları)
        var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
            c.IncludeXmlComments(xmlPath);
    });

    // ─── CORS ───────────────────────────────────────────────────────────────
    var allowedOrigins = builder.Configuration
        .GetSection("Cors:AllowedOrigins")
        .Get<string[]>() ?? ["http://localhost:4200"];

    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials());
    });

    // ─── Rate Limiting (AspNetCoreRateLimit) ─────────────────────────────────
    builder.Services.AddMemoryCache();
    builder.Services.AddInMemoryRateLimiting();
    builder.Services.Configure<IpRateLimitOptions>(
        builder.Configuration.GetSection("IpRateLimiting"));
    builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

    // ─── Health Checks ──────────────────────────────────────────────────────
    builder.Services.AddHealthChecks()
        .AddCheck<DatabaseHealthCheck>("database", tags: ["ready", "live"])
        .AddCheck<BlobStorageHealthCheck>("blob_storage", tags: ["ready"]);

    // ─── Hangfire (SQL Server bağlantısı varsa etkinleştir) ────────────────
    var hangfireConn = builder.Configuration.GetConnectionString("Hangfire");
    if (!string.IsNullOrEmpty(hangfireConn))
    {
        builder.Services.AddHangfire(cfg => cfg
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(hangfireConn, new SqlServerStorageOptions
            {
                CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                QueuePollInterval = TimeSpan.Zero,
                UseRecommendedIsolationLevel = true,
                DisableGlobalLocks = true,
            }));

        builder.Services.AddHangfireServer();
    }

    // ─── Application Insights (bağlantı dizesi varsa etkinleştir) ──────────
    if (!string.IsNullOrEmpty(builder.Configuration["ApplicationInsights:ConnectionString"]))
        builder.Services.AddApplicationInsightsTelemetry();

    // ──────────────────────────────────────────────────────────────────────────
    var app = builder.Build();
    // ──────────────────────────────────────────────────────────────────────────

    // ─── Middleware Pipeline ────────────────────────────────────────────────
    app.UseSerilogRequestLogging();
    app.UseMiddleware<GlobalExceptionMiddleware>();

    // Rate limiting — auth'tan önce (brute-force koruması için)
    app.UseIpRateLimiting();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "TaskNest API v1");
            c.RoutePrefix = "swagger";
            c.DisplayRequestDuration();
        });
    }

    app.UseCors();

    // Development'ta HTTPS yönlendirmesi kapalı (HTTP profili çalışırken port bulunamıyor)
    if (!app.Environment.IsDevelopment())
        app.UseHttpsRedirection();

    // Authentication → TenantResolution → Authorization (sıra kritik)
    app.UseAuthentication();
    app.UseMiddleware<TenantResolutionMiddleware>();
    app.UseAuthorization();

    // ─── Hangfire Dashboard ─────────────────────────────────────────────────
    if (!string.IsNullOrEmpty(hangfireConn))
    {
        var dashUser = app.Configuration["Hangfire:DashboardUser"] ?? "admin";
        var dashPass = app.Configuration["Hangfire:DashboardPassword"] ?? "changeme";

        app.UseHangfireDashboard("/hangfire", new DashboardOptions
        {
            Authorization = [new HangfireDashboardAuthFilter(dashUser, dashPass)],
            DashboardTitle = "TaskNest — Hangfire Dashboard",
        });

        // Recurring job'ları kaydet — Hangfire storage hazır değilse uyarı loguyla atla
        try
        {
            RecurringJob.AddOrUpdate<TaskDueReminderJob>(
                "task-due-reminder",
                job => job.ExecuteAsync(),
                "0 8 * * *"); // Her gün 08:00 UTC

            RecurringJob.AddOrUpdate<RefreshTokenCleanupJob>(
                "refresh-token-cleanup",
                job => job.ExecuteAsync(),
                "0 3 * * *"); // Her gün 03:00 UTC

            RecurringJob.AddOrUpdate<AttachmentBlobCleanupJob>(
                "attachment-blob-cleanup",
                job => job.ExecuteAsync(),
                "0 4 * * *"); // Her gün 04:00 UTC
        }
        catch (Exception ex)
        {
            var logger = app.Services.GetRequiredService<ILogger<Program>>();
            logger.LogWarning(ex, "Hangfire recurring job kaydı başarısız — uygulama çalışmaya devam ediyor.");
        }
    }

    // ─── Endpoints ──────────────────────────────────────────────────────────
    app.MapControllers();
    app.MapHub<BoardHub>("/hubs/board");

    // /health — tüm check'ler, detaylı JSON
    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = WriteHealthCheckResponse,
    });

    // /health/ready — DB + blob (uygulama istek almaya hazır mı)
    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = c => c.Tags.Contains("ready"),
        ResponseWriter = WriteHealthCheckResponse,
    });

    // /health/live — uygulama ayakta mı (no checks, sadece 200)
    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = _ => false,
    });

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Uygulama beklenmedik şekilde sonlandı.");
}
finally
{
    Log.CloseAndFlush();
}

// ─── Yardımcı: Health check detaylı JSON response writer ────────────────────
static Task WriteHealthCheckResponse(HttpContext context, HealthReport report)
{
    context.Response.ContentType = MediaTypeNames.Application.Json;

    var response = new
    {
        status = report.Status.ToString(),
        totalDurationMs = (int)report.TotalDuration.TotalMilliseconds,
        entries = report.Entries.Select(e => new
        {
            name = e.Key,
            status = e.Value.Status.ToString(),
            description = e.Value.Description,
            durationMs = (int)e.Value.Duration.TotalMilliseconds,
            error = e.Value.Exception?.Message,
        }),
    };

    return context.Response.WriteAsync(
        JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
        }));
}

// WebApplicationFactory için public erişilebilir
public partial class Program { }
