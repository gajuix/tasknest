using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TaskNest.Application.Auth;
using TaskNest.Application.Authorization;
using TaskNest.Application.Project;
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

        return services;
    }
}
