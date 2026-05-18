using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;
using TaskNest.Api.Filters;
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
    // IConfiguration delegate kullanılır — build zamanında değil, istek geldiğinde okunur.
    // Bu pattern WebApplicationFactory testleri ile uyumludur.
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            var jwtSection = builder.Configuration.GetSection("Jwt");
            var secretKey = jwtSection["SecretKey"] ?? string.Empty;

            // Claim tip dönüşümünü kapat: "sub" → "sub" kalır, ClaimTypes.NameIdentifier'a çevrilmez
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
                // "role" kısa claim adı — JwtTokenGenerator ile tutarlı
                RoleClaimType = "role",
                NameClaimType = "sub",
                ClockSkew = TimeSpan.FromSeconds(30),
            };

            // SignalR için query string token desteği (Phase 3)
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

    // BoardEventBroadcaster Api'de — IHubContext<BoardHub> BoardHub tipini gerektirir
    builder.Services.AddScoped<IBoardEventBroadcaster, BoardEventBroadcaster>();

    // ─── Controllers ────────────────────────────────────────────────────────
    // ValidationActionFilter: FluentValidation validator'larını request pipeline'a bağlar
    builder.Services.AddControllers(options =>
        options.Filters.Add<ValidationActionFilter>());
    builder.Services.AddScoped<ValidationActionFilter>();

    // ─── Swagger ────────────────────────────────────────────────────────────
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo { Title = "TaskNest API", Version = "v1" });
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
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

    // ─── Health checks ──────────────────────────────────────────────────────
    builder.Services.AddHealthChecks();

    var app = builder.Build();

    // ─── Middleware Pipeline ────────────────────────────────────────────────
    app.UseSerilogRequestLogging();
    app.UseMiddleware<GlobalExceptionMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();
    app.UseCors();

    // Authentication → TenantResolution → Authorization (sıra önemli)
    app.UseAuthentication();
    app.UseMiddleware<TenantResolutionMiddleware>();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHub<BoardHub>("/hubs/board");
    app.MapHealthChecks("/health");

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

// WebApplicationFactory için public erişilebilir
public partial class Program { }
