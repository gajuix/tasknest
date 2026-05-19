using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskNest.Application.Storage;
using TaskNest.Core.Interfaces;
using TaskNest.Infrastructure.Data;
using TaskNest.Infrastructure.MultiTenancy;
using TaskNest.Infrastructure.Repositories;
using TaskNest.Infrastructure.Security;
using TaskNest.Infrastructure.Storage;

namespace TaskNest.Infrastructure;

/// <summary>Infrastructure katmanı servis kayıt extension metodu. Program.cs'ten builder.Services.AddInfrastructure(...) şeklinde çağrılır.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext — scoped
        services.AddDbContext<TaskNestDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        // Multi-tenancy — scoped (her istek için ayrı tenant state)
        services.AddScoped<ITenantProvider, TenantProvider>();

        // Repositories — scoped
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IWorkspaceRepository, WorkspaceRepository>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IBoardRepository, BoardRepository>();
        services.AddScoped<IListRepository, ListRepository>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<ILabelRepository, LabelRepository>();
        services.AddScoped<ISubtaskRepository, SubtaskRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IInvitationRepository, InvitationRepository>();
        services.AddScoped<IAttachmentRepository, AttachmentRepository>();
        services.AddScoped<ITimeEntryRepository, TimeEntryRepository>();
        services.AddScoped<IActivityLogRepository, ActivityLogRepository>();

        // Blob Storage (Azurite veya Azure)
        services.AddSingleton<IBlobStorageService, AzureBlobStorageService>();

        // Unit of Work — scoped
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // JWT — scoped
        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

        // Password hasher — BCrypt implementation Infrastructure'da (BCrypt.Net-Next paketi burada)
        services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();

        return services;
    }
}
