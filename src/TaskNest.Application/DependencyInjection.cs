using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TaskNest.Application.Activity;
using TaskNest.Application.BackgroundJobs;
using TaskNest.Application.Attachments;
using TaskNest.Application.Auth;
using TaskNest.Application.Authorization;
using TaskNest.Application.RealTime;
using TaskNest.Application.Boards;
using TaskNest.Application.TimeEntries;
using TaskNest.Application.Labels;
using TaskNest.Application.Lists;
using TaskNest.Application.Notifications;
using TaskNest.Application.Project;
using TaskNest.Application.Comments;
using TaskNest.Application.Subtasks;
using TaskNest.Application.Tasks;
using TaskNest.Application.Users;
using TaskNest.Application.Workspace;

namespace TaskNest.Application;

/// <summary>Application katmanı servis kayıt extension metodu. Program.cs'ten builder.Services.AddApplication() şeklinde çağrılır.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // AutoMapper — tüm profilleri otomatik tarar
        services.AddAutoMapper(Assembly.GetExecutingAssembly());

        // FluentValidation — tüm validator'ları otomatik kayıt eder
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        // Auth servisi
        services.AddScoped<IAuthService, AuthService>();

        // Authorization helper
        services.AddScoped<IWorkspaceAuthorizationService, WorkspaceAuthorizationService>();

        // Phase 2 servisleri
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<IProjectService, ProjectService>();

        // Phase 2 (DUR 5) servisleri
        services.AddScoped<IBoardService, BoardService>();
        services.AddScoped<IListService, ListService>();
        services.AddScoped<ILabelService, LabelService>();

        // Phase 2 (DUR 6) servisleri
        services.AddScoped<IUserService, UserService>();

        // Phase 3 (DUR 7) servisleri
        services.AddScoped<ITaskService, TaskService>();

        // Phase 3 (DUR 8) servisleri
        services.AddScoped<ISubtaskService, SubtaskService>();
        services.AddScoped<ICommentService, CommentService>();

        // Phase 3 (DUR 9) — BoardAccessChecker (BoardEventBroadcaster Api'de kayıtlanır)
        services.AddScoped<IBoardAccessChecker, BoardAccessChecker>();

        // Phase 3 (DUR 10) servisleri
        services.AddScoped<IAttachmentService, AttachmentService>();
        services.AddScoped<ITimeEntryService, TimeEntryService>();

        // Phase 3 (DUR 11) servisleri
        services.AddScoped<IActivityLogger, ActivityLogger>();
        services.AddScoped<IActivityService, ActivityService>();
        services.AddScoped<INotificationService, NotificationService>();

        // Phase 4 (DUR 12) — Hangfire background job servisleri
        services.AddScoped<ITaskDueReminderService, TaskDueReminderService>();
        services.AddScoped<IRefreshTokenCleanupService, RefreshTokenCleanupService>();
        services.AddScoped<IAttachmentCleanupService, AttachmentCleanupService>();

        return services;
    }
}
